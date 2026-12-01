// ============================================================
// Клас: StoneGolemBuilder
// Відповідальність: робить «кам'яного» Голема з аркушів Воїна Tiny Swords (CC0, похідні дозволені) (E8-T9, варіант А): у кожному кадрі 192×192
//   броня (пісочні тони) → теплий камінь (рампа з дерева палітри) з детермінованими темними крапинками й плямами моху,
//   командні кольори (плюмаж, щит) і контур чорнилом лишаються; фігура ширша (×StretchX відносно центру клітинки) — інший силует.
//   Пише Art/Units/Golem/Golem_{Blue,Red}.png і нарізає так само, як Warrior (SliceConfig, префікс Golem_{Blue,Red}). ThirdParty не змінюється.
// Хто викликає / від чого залежить: UnitAnimationGenerator.GenerateAll (перед кліпами), SliceConfigCreator (записи), UnitVisualSpec. Лише Editor.
// Ключові правила GDD: §Р7 — Голем на кліпах Воїна (у паку голема нема); рецензія E8 — Голем не має бути копією Воїна.
// ============================================================
using System.IO;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class StoneGolemBuilder
    {
        public const string Root = "Assets/_Game/Art/Units/Golem";
        private const string Warrior = "Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Troops/Warrior/";
        private const int Cell = 192;
        private const float StretchX = 1.15f;                 // ширше за Воїна — масивніший силует
        private const float InkDistance = 0.12f;              // ближче до чорнила — контур, не чіпаємо
        private const float SpeckleChance = 0.10f, MossChance = 0.07f;
        // Рецензія v1.2 (P0-1): теплий «глиняний» камінь був майже як пісочна броня Воїна. Тепер холодний сланець (чорнило + піна палітри)
        // з більшою часткою моху: Голем темний і синьо-сірий, Воїн світлий і пісочний.
        private static readonly Color StoneDark = Color.Lerp(GamePalette.Ink, GamePalette.Foam, 0.25f);
        private static readonly Color StoneMid = Color.Lerp(GamePalette.Ink, GamePalette.Foam, 0.42f);
        private static readonly Color StoneLight = Color.Lerp(GamePalette.Ink, GamePalette.Foam, 0.6f);

        /// <summary>Шлях аркуша для команди (Blue — гравець, Red — ворог).</summary>
        public static string SheetPath(string color) => Root + "/Golem_" + color + ".png";

        /// <summary>Створює й нарізає обидва аркуші, якщо їх ще нема.</summary>
        public static void EnsureAll()
        {
            UnitAnimationGenerator.EnsureFolder(Root);
            foreach (string color in new[] { "Blue", "Red" })
            {
                string dst = SheetPath(color);
                if (File.Exists(Path.GetFullPath(dst))) continue;
                Build(Warrior + color + "/Warrior_" + color + ".png", dst);
                Import(dst);
                SpriteSheetSlicer.SliceGrid(dst, Cell, Cell, SliceConfigCreator.UnitPivot, "Golem_" + color);
            }
        }

        /// <summary>Перемальовує обидва аркуші поверх наявних (ті самі .meta і нарізка) — після зміни кольорів каменю.</summary>
        public static void RebuildAll()
        {
            foreach (string color in new[] { "Blue", "Red" })
            {
                Build(Warrior + color + "/Warrior_" + color + ".png", SheetPath(color));
                AssetDatabase.ImportAsset(SheetPath(color), ImportAssetOptions.ForceUpdate);
            }
        }

        private static void Build(string src, string dst)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(src)));
            int w = tex.width, h = tex.height;
            Color32[] from = tex.GetPixels32();
            var to = new Color32[from.Length];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int cellX = x % Cell, cellLeft = x - cellX;
                int sx = cellLeft + Mathf.RoundToInt(Cell * 0.5f + (cellX + 0.5f - Cell * 0.5f) / StretchX - 0.5f);   // розтяг від центру клітинки
                Color32 c = from[y * w + Mathf.Clamp(sx, cellLeft, cellLeft + Cell - 1)];
                to[y * w + x] = c.a < 128 ? c : Stone(c, x % Cell, y % Cell);
            }
            tex.SetPixels32(to);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(dst), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // Пісочна броня → камінь за яскравістю; контур і командні кольори — як були. (x, y) у клітинці — однаковий візерунок у всіх кадрах.
        private static Color32 Stone(Color32 c32, int x, int y)
        {
            Color c = c32;
            if (Distance(c, GamePalette.Ink) < InkDistance) return c32;
            Color.RGBToHSV(c, out float hue, out float sat, out float val);
            bool armor = sat < 0.12f || (hue > 0.05f && hue < 0.2f);
            if (!armor) return c32;
            Color stone = val > 0.85f ? StoneLight : val > 0.7f ? StoneMid : StoneDark;
            float roll = Hash(x, y);
            if (roll < MossChance) stone = GamePalette.GrassShade;
            else if (roll < MossChance + SpeckleChance) stone = Color.Lerp(stone, StoneDark, 0.6f);
            stone.a = c.a;
            return stone;
        }

        private static float Distance(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        // Детермінований «шум» 0..1 за координатами (без UnityEngine.Random).
        private static float Hash(int x, int y)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return (h & 0xFFFF) / 65535f;
        }

        // Як піксель-арт Tiny Swords у SpriteImportRules: Point, PPU 64, mip-мапи, без компресії.
        private static void Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
