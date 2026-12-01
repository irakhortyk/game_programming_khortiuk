// ============================================================
// Клас: PixelDroneBuilder
// Відповідальність: робить піксельного Дрона з растрового кажана bevouliin (CC0, похідні дозволені) у стилі Tiny Swords (E8-T9): кожен кадр
//   зменшується до сітки Height px (колір — середнє непрозорих пікселів блоку, альфа — покриття ≥ 0,5), кольори зводяться до рампи команди
//   з GamePalette (чорнило — контур, темний / основний / світлий — тіло, світлий текст — очі), навколо — контур чорнилом 1 px.
//   Синя (гравець) і червона (ворог) версії — окремі PNG, тому tint на префабі білий. Point-фільтр, PPU підібрано так, щоб розмір у світі
//   лишився як у кажана (409 px при PPU 400). ThirdParty не змінюється — пишуться лише нові файли в Art/Units/Drone. Ідемпотентно.
// Хто викликає / від чого залежить: UnitAnimationGenerator.GenerateAll (перед кліпами), UnitVisualSpec (шляхи кадрів). Лише Editor.
// Ключові правила GDD: §Р7 — комплект A; арт-біблія — один піксельний стиль (рецензія E8: растровий Дрон — найбільший стильовий розрив).
// ============================================================
using System.IO;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class PixelDroneBuilder
    {
        public const string Root = "Assets/_Game/Art/Units/Drone";
        private const string Source = "Assets/ThirdParty/FlappyBat_CC0/bat_";
        private const int Frames = 2;
        private const int Height = 46;                 // px сітки: піксель ≈ піксель Tiny Swords юніта ×1,2 на екрані
        private const float SourcePpu = 400f;          // як у SpriteImportRules для FlappyBat: 409 px ≈ 1 одиниця
        private const float InkLum = 0.22f, DarkLum = 0.45f, MidLum = 0.68f, WhiteLum = 0.82f, WhiteSat = 0.2f;   // межі рампи (яскравість / насиченість)

        /// <summary>Шлях кадру frame (1..2) для команди: Drone_Blue_1.png…</summary>
        public static string FramePath(bool player, int frame) => Root + "/Drone_" + (player ? "Blue" : "Red") + "_" + frame + ".png";

        /// <summary>Створює 4 PNG (2 кадри × 2 команди), якщо їх ще нема.</summary>
        public static void EnsureAll()
        {
            UnitAnimationGenerator.EnsureFolder(Root);
            for (int f = 1; f <= Frames; f++)
            {
                foreach (bool player in new[] { true, false })
                {
                    string path = FramePath(player, f);
                    if (File.Exists(Path.GetFullPath(path))) continue;
                    Build(Source + f + ".png", path, player);
                }
            }
        }

        private static void Build(string src, string dst, bool player)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(src)));
            int h = Height, w = Mathf.RoundToInt(tex.width * (float)Height / tex.height);
            var solid = new bool[w * h];
            var colors = new Color[w * h];
            float bx = (float)tex.width / w, by = (float)tex.height / h;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color sum = Color.clear;
                int n = 0, total = 0;
                for (int sy = (int)(y * by); sy < (int)((y + 1) * by); sy++)
                for (int sx = (int)(x * bx); sx < (int)((x + 1) * bx); sx++, total++)
                {
                    Color c = tex.GetPixel(sx, sy);
                    if (c.a < 0.5f) continue;
                    sum += c;
                    n++;
                }
                solid[y * w + x] = n * 2 >= total;
                colors[y * w + x] = n > 0 ? Ramp(sum / n, player) : Color.clear;
            }
            Object.DestroyImmediate(tex);
            Write(dst, Outline(solid, colors, w, h), w + 2, h + 2);
        }

        // Колір кажана → тон палітри команди за яскравістю; білі очі лишаються світлими.
        private static Color Ramp(Color c, bool player)
        {
            Color.RGBToHSV(c, out _, out float s, out float v);
            if (v < InkLum) return GamePalette.Ink;
            if (v > WhiteLum && s < WhiteSat) return GamePalette.TextLight;
            if (v < DarkLum) return player ? GamePalette.Player * 0.75f + GamePalette.Ink * 0.25f : GamePalette.Enemy * 0.75f + GamePalette.Ink * 0.25f;
            if (v < MidLum) return player ? GamePalette.Player : GamePalette.Enemy;
            return player ? GamePalette.PlayerLight : GamePalette.EnemyLight;
        }

        // Полотно на 1 px більше з кожного боку: непрозорі пікселі — свій колір, сусіди непрозорих — чорнило.
        private static Color32[] Outline(bool[] solid, Color[] colors, int w, int h)
        {
            int W = w + 2, H = h + 2;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int ix = x - 1, iy = y - 1;
                bool inside = ix >= 0 && iy >= 0 && ix < w && iy < h && solid[iy * w + ix];
                if (inside) { Color c = colors[iy * w + ix]; c.a = 1f; px[y * W + x] = c; continue; }
                if (Near(solid, w, h, ix, iy)) px[y * W + x] = GamePalette.Ink;
            }
            return px;
        }

        private static bool Near(bool[] solid, int w, int h, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if ((dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < w && ny < h && solid[ny * w + nx]) return true;
            }
            return false;
        }

        // PNG → Sprite Single, Point, mip-мапи (як світ, E8-T2), PPU — щоб розмір у світі збігся з кажаном.
        private static void Write(string path, Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = SourcePpu * Height / 409f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
