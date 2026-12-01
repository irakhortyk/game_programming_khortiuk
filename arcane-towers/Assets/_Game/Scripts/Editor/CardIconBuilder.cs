// ============================================================
// Клас: CardIconBuilder
// Відповідальність: генерує іконки карт 128×128 PNG в Art/CardIcons/<cardId>.png і записує їх у CardData.icon: для війська — перший кадр Idle
//   (спрайт Body префаба гравця з його tint-ом), для Вогняної кулі — кадр Fire, для Лікування — піксельне серце ShapeSprites.PixelHeart (E8-T9) кольору Heal. Пікселі копіюються з PNG
//   на диску (LoadImage) без камери: обрізка до непрозорих меж, масштаб «найближчий сусід» у 90 % іконки, tint множенням. Ідемпотентно.
//   E8-T7: поруч — сіра версія <cardId>_off.png (яскравість без кольору, темніша) → CardData.iconDisabled: недоступна карта сіра, а не «оливкова».
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build Card Icons або ArenaBootstrapper.BuildArena. Потрібні префаби юнітів
//   (UnitPrefabBuilder) і нарізані аркуші (SliceConfig). Лише Editor.
// Ключові правила GDD: §10 — іконки карт у HUD; тікет E4-T8 (замість тимчасової камери + RenderTexture — пряме копіювання пікселів, те саме зображення без залежності від рендера).
// ============================================================
using System.IO;
using ArcaneTowers.Cards;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class CardIconBuilder
    {
        public const string IconsRoot = "Assets/_Game/Art/CardIcons";
        public const int Size = 128;
        private const float FillRatio = 0.9f;        // частка іконки під спрайт
        private const int FireFrame = 3;             // кадр Fire з найвищим полум'ям
        private static readonly Color HealTint = ArcaneTowers.UI.GamePalette.Heal;   // E8-T6: колір лікування з арт-біблії
        private const float DisabledBrightness = 0.8f;
        private const float BoundsAlpha = 0.5f;          // E8-T9: межі іконки — за пікселями з альфою > 0,5   // E8-T7: сіра іконка трохи темніша за кольорову

        [MenuItem("Tools/Arcane Towers/Build Card Icons")]
        public static void BuildAllMenu()
        {
            Debug.Log("CardIconBuilder: " + BuildAll() + " іконок у " + IconsRoot);
        }

        /// <summary>Іконка для кожної CardData у Data/Cards. Повертає кількість.</summary>
        public static int BuildAll()
        {
            UnitAnimationGenerator.EnsureFolder(IconsRoot);
            var config = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { "Assets/_Game/Data/Cards" }))
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                Sprite source = Source(card, config, out Color tint);
                if (source == null) continue;
                string path = IconsRoot + "/" + card.cardId + ".png";
                WriteIcon(source, tint, path);                              // E8-T9: серце вже піксельне з контуром — HardenAndOutline не потрібен
                card.icon = ImportIcon(path);
                string offPath = IconsRoot + "/" + card.cardId + "_off.png";
                WriteGrey(path, offPath);
                card.iconDisabled = ImportIcon(offPath);
                EditorUtility.SetDirty(card);
                n++;
            }
            AssetDatabase.SaveAssets();
            return n;
        }

        // Військо — спрайт Body префаба гравця (перший кадр Idle) і його tint; куля — кадр Fire; лікування — серце Kenney зеленим.
        private static Sprite Source(CardData card, SliceConfig config, out Color tint)
        {
            tint = Color.white;
            if (card.kind == CardKind.Troop)
            {
                if (card.unit == null || card.unit.visualPrefabPlayer == null) return null;
                var body = card.unit.visualPrefabPlayer.transform.Find("Body").GetComponent<SpriteRenderer>();
                tint = body.color;
                return body.sprite;
            }
            if (card.spell != null && card.spell.effect == SpellEffect.Damage)
            {
                return UnitAnimationGenerator.RowSprites(config, "Fire", "Fire")[FireFrame];
            }
            tint = HealTint;
            return ShapeSprites.PixelHeart();                               // E8-T9: власне піксельне серце (частинка Kenney мала градієнт)
        }

        /// <summary>Копіює непрозору частину спрайта в квадрат Size×Size (найближчий сусід, збережені пропорції) і пише PNG.</summary>
        public static void WriteIcon(Sprite sprite, Color tint, string path)
        {
            // Шлях і rect — від самого спрайта, а не від sprite.texture/textureRect: після пакування в атлас (E4-T9) ті вказують на сторінку атласа.
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(Path.GetFullPath(AssetDatabase.GetAssetPath(sprite))));
            RectInt bounds = OpaqueBounds(source, sprite.rect, BoundsAlpha);
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var clear = new Color32[Size * Size];
            icon.SetPixels32(clear);
            float scale = Size * FillRatio / Mathf.Max(bounds.width, bounds.height);
            int w = Mathf.RoundToInt(bounds.width * scale), h = Mathf.RoundToInt(bounds.height * scale);
            int ox = (Size - w) / 2, oy = (Size - h) / 2;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx = bounds.xMin + Mathf.Min(bounds.width - 1, (int)(x / scale));
                int sy = bounds.yMin + Mathf.Min(bounds.height - 1, (int)(y / scale));
                icon.SetPixel(ox + x, oy + y, source.GetPixel(sx, sy) * tint);
            }
            icon.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), icon.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(icon);
        }

        /// <summary>E8-T7: сіра копія PNG src → dst (яскравість за людським сприйняттям × DisabledBrightness, альфа та сама).</summary>
        public static void WriteGrey(string src, string dst)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(src)));
            Color32[] px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt((0.3f * px[i].r + 0.59f * px[i].g + 0.11f * px[i].b) * DisabledBrightness);
                px[i] = new Color32(v, v, v, px[i].a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(dst), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // Найменший прямокутник із непрозорими пікселями всередині textureRect; порожній спрайт → весь rect.
        private static RectInt OpaqueBounds(Texture2D tex, Rect rect, float minAlpha)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = (int)rect.yMin; y < (int)rect.yMax; y++)
            for (int x = (int)rect.xMin; x < (int)rect.xMax; x++)
            {
                if (tex.GetPixel(x, y).a <= minAlpha) continue;   // E8-T9: м'які тіні й сяйво не зсувають центр і не зменшують іконку
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            if (maxX < 0) return new RectInt((int)rect.xMin, (int)rect.yMin, (int)rect.width, (int)rect.height);
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        // Імпорт PNG як UI-спрайта: Point (піксель-арт збільшено), без компресії, PPU 100.
        private static Sprite ImportIcon(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
