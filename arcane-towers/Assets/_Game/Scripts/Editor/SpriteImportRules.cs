// ============================================================
// Клас: SpriteImportRules
// Відповідальність: однаково налаштовує TextureImporter для всіх PNG в Assets/ThirdParty/ (самі файли не змінює):
//   Sprite, без компресії, alphaIsTransparency, FullRect; фільтр і PPU — за паком (піксель-арт Tiny Swords: Point, 64;
//   растрові Kenney/кажан: Bilinear); Multiple для аркушів зі SliceConfig, інакше Single; споруди — pivot знизу.
//   Mipmap (E8-T2) — лише світовий піксель-арт Tiny Swords (усе, крім UI/): на 1080p тайл 64 px малюється ≈ 33 px, і Point без mipmap
//   бере кожен другий піксель — трава й юніти «рябіють». З mipmap GPU бере рівень 32 px (усереднений 2×2) — чисто й без мерехтіння.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Apply Import Rules або eval ArcaneTowers.Editor.SpriteImportRules.Apply().
//   Читає SliceConfig. Лише Editor. Ідемпотентно: реімпортує лише текстури, де щось змінилося.
// Ключові правила GDD: §Р9 (pivot споруд знизу), тікет E4-T2 (тайл 64 px = 1 юніт; кажан ≈ 1 юніт заввишки).
// ============================================================
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SpriteImportRules
    {
        private const string Root = "Assets/ThirdParty";
        private const int MaxSize = 2048;
        private static readonly Vector2 BuildingPivot = new Vector2(0.5f, 0.1f);

        private struct PackRule
        {
            public string folder;
            public FilterMode filter;
            public float ppu;
            public bool mipmaps;
            public PackRule(string folder, FilterMode filter, float ppu, bool mipmaps = false) { this.folder = folder; this.filter = filter; this.ppu = ppu; this.mipmaps = mipmaps; }
        }

        // 9-slice межі (left, bottom, right, top) у px для спрайтів, які малюються як Sliced (смуги HP споруд, E4-T5).
        private const string UiPack = Root + "/Kenney_UIPack/PNG/";
        private static readonly Vector4 ButtonBorder = new Vector4(12f, 12f, 12f, 12f);
        private const string TsUi = Root + "/TinySwords_CC0/UI/";
        private static readonly Vector4 TsBorder = new Vector4(20f, 20f, 20f, 20f);          // 9-slice панелі/кнопки Tiny Swords 192 px (бортик ≈ 18 px)
        private static readonly Vector4 RibbonBorder = new Vector4(64f, 0f, 64f, 0f);        // стрічка 192×64 — лише боки
        private static readonly Dictionary<string, Vector4> NineSliceBorders = new Dictionary<string, Vector4>
        {
            { UiPack + "Grey/Default/button_rectangle_flat.png", ButtonBorder },
            { UiPack + "Blue/Default/button_rectangle_flat.png", ButtonBorder },
            { UiPack + "Red/Default/button_rectangle_flat.png", ButtonBorder },
            { UiPack + "Yellow/Default/button_square_border.png", ButtonBorder },           // рамка вибору (E4-T8)
            { TsUi + "Banners/Carved_9Slides.png", TsBorder },
            { TsUi + "Buttons/Button_Blue_9Slides.png", TsBorder },
            { TsUi + "Buttons/Button_Blue_9Slides_Pressed.png", TsBorder },
            { TsUi + "Buttons/Button_Red_9Slides.png", TsBorder },
            { TsUi + "Buttons/Button_Red_9Slides_Pressed.png", TsBorder },
            { TsUi + "Ribbons/Ribbon_Yellow_3Slides.png", RibbonBorder },
            { TsUi + "Ribbons/Ribbon_Blue_3Slides.png", RibbonBorder },          // E8-T3: рахунок гравця
            { TsUi + "Ribbons/Ribbon_Red_3Slides.png", RibbonBorder },           // E8-T3: рахунок ШІ
        };

        private static readonly PackRule[] Rules =
        {
            new PackRule(Root + "/TinySwords_CC0/", FilterMode.Point, 64f, true),  // піксель-арт: тайл 64 px = 1 юніт; mipmap — крім UI/ (E8-T2)
            new PackRule(Root + "/FlappyBat_CC0/", FilterMode.Bilinear, 400f),     // растровий кажан 409 px заввишки ≈ 1 юніт
            new PackRule(Root + "/Kenney_UIPack/", FilterMode.Bilinear, 100f),     // uGUI: reference PPU Canvas = 100 → нативний розмір
            new PackRule(Root + "/Kenney_ParticlePack/", FilterMode.Bilinear, 100f),
        };

        [MenuItem("Tools/Arcane Towers/Apply Import Rules")]
        public static void ApplyMenu()
        {
            Apply();
        }

        /// <summary>Проходить усі Texture2D у ThirdParty; повертає кількість реімпортованих текстур.</summary>
        public static int Apply()
        {
            SliceConfig config = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Root });
            int changed = 0;
            try
            {
                AssetDatabase.StartAssetEditing();   // реімпорти збираються в один пакет
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (ApplyTo(path, config != null && config.Contains(path))) changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();
            Debug.Log("SpriteImportRules: " + guids.Length + " текстур, реімпортовано " + changed);
            return changed;
        }

        /// <summary>Застосовує правила до однієї текстури; true — якщо налаштування змінились і запущено реімпорт.</summary>
        public static bool ApplyTo(string path, bool multiple)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            PackRule rule = RuleFor(path);
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            string before = Snapshot(importer, s);

            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)(multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single);
            s.filterMode = rule.filter;
            s.mipmapEnabled = rule.mipmaps && !path.Contains("/TinySwords_CC0/UI/");   // uGUI малює UI ≈ 1:1 — mipmap не потрібні
            s.alphaIsTransparency = true;
            s.spritePixelsPerUnit = rule.ppu;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.wrapMode = TextureWrapMode.Clamp;
            if (NineSliceBorders.TryGetValue(path, out Vector4 border))
            {
                s.spriteBorder = border;
            }
            if (!multiple && path.Contains("/Buildings/"))
            {
                // Башти й замки — одиночні спрайти, pivot знизу, щоб сортування по Y і «посадка» на землю були правильні.
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = BuildingPivot;
            }
            importer.SetTextureSettings(s);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = MaxSize;
            if (Snapshot(importer, s) == before) return false;
            importer.SaveAndReimport();
            return true;
        }

        private static PackRule RuleFor(string path)
        {
            for (int i = 0; i < Rules.Length; i++)
                if (path.StartsWith(Rules[i].folder)) return Rules[i];
            return new PackRule(Root, FilterMode.Bilinear, 100f);
        }

        private static string Snapshot(TextureImporter imp, TextureImporterSettings s)
        {
            return s.textureType + "|" + s.spriteMode + "|" + s.filterMode + "|" + s.mipmapEnabled + "|" + s.alphaIsTransparency
                   + "|" + s.spritePixelsPerUnit + "|" + s.spriteMeshType + "|" + s.wrapMode + "|" + s.spriteAlignment + "|" + s.spritePivot
                   + "|" + s.spriteBorder + "|" + imp.textureCompression + "|" + imp.maxTextureSize;
        }
    }
}
