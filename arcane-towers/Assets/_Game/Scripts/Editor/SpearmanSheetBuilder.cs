// ============================================================
// Клас: SpearmanSheetBuilder
// Відповідальність: аркуші Списника (після E7-T5, на прохання користувача «він без списа»): з аркушів гобліна з факелом Tiny Swords
//   (CC0, похідні дозволені): вогонь і іскри прибрано, у кожному кадрі напрям держака — від руки до обмотки факела, держак подовжено
//   й на кінці, де горів вогонь, домальовано піксельний наконечник-листок зі сталі з контуром чорнилом. Решта пікселів без змін. Пише Art/Units/Spearman/Spearman_{Blue,Red}.png і нарізає
//   (SliceConfig, префікс Spearman_{Blue,Red}). ThirdParty не змінюється. Ідемпотентно.
// Хто викликає / від чого залежить: UnitAnimationGenerator.GenerateAll (перед кліпами), SliceConfigCreator (записи), UnitVisualSpec. Лише Editor.
// Ключові правила GDD: CLAUDE.md — нова карта даними; вигляд нового юніта — похідний спрайт (як PixelDroneBuilder, StoneGolemBuilder).
// ============================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SpearmanSheetBuilder
    {
        public const string Root = "Assets/_Game/Art/Units/Spearman";
        public const int Cell = 192;
        private const string Torch = "Assets/ThirdParty/TinySwords_CC0/Factions/Goblins/Troops/Torch/";
        // Вогонь аркуша Torch — рівно три кольори (виміряно гістограмою): білий центр, жовтий, помаранчевий край.
        private static readonly Color32 FireWhite = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        private static readonly Color32 FireYellow = new Color32(0xFF, 0xED, 0x44, 0xFF);
        private static readonly Color32 FireOrange = new Color32(0xD9, 0x94, 0x5F, 0xFF);
        private static readonly Color32 Ember = new Color32(0x9E, 0x74, 0x66, 0xFF);   // іскри вогню
        private static readonly Color32 WoodC = new Color32(0x68, 0x57, 0x57, 0xFF);   // колір держака факела
        private static readonly Color32 Wrap = new Color32(0xEF, 0xE1, 0xAB, 0xFF);    // обмотка біля вогню — кінець держака
        private static readonly Color32 Skin = new Color32(0x38, 0xB2, 0x51, 0xFF);    // рука гобліна
        private static readonly Color32 SkinLight = new Color32(0x95, 0xD5, 0x62, 0xFF);
        private const float HandMin = 3f, HandMax = 22f;   // де шукати руку від обмотки (px)
        private static readonly Color32 InkC = new Color32(0x16, 0x1C, 0x2E, 0xFF);
        private const float ShaftExtra = 9f;         // наскільки подовжити держак до наконечника (px) — факел коротший за спис
        private const float HeadLength = 20f, HeadHalfWidth = 6f;   // наконечник-листок (px аркуша)
        private static readonly Color32 SteelLight = new Color32(0xF2, 0xF6, 0xFA, 0xFF);
        private static readonly Color32 SteelMid = new Color32(0xB9, 0xC6, 0xD3, 0xFF);
        private static readonly Color32 SteelDark = new Color32(0x7C, 0x8B, 0x9C, 0xFF);

        /// <summary>Шлях аркуша команди (Blue — гравець, Red — ворог).</summary>
        public static string SheetPath(string color) => Root + "/Spearman_" + color + ".png";

        /// <summary>Створює й нарізає обидва аркуші, якщо їх ще нема.</summary>
        public static void EnsureAll()
        {
            UnitAnimationGenerator.EnsureFolder(Root);
            foreach (string color in new[] { "Blue", "Red" })
            {
                string dst = SheetPath(color);
                if (File.Exists(Path.GetFullPath(dst))) continue;
                Build(Torch + color + "/Torch_" + color + ".png", dst);
                Import(dst);
                SpriteSheetSlicer.SliceGrid(dst, Cell, Cell, SliceConfigCreator.UnitPivot, "Spearman_" + color);
            }
        }

        /// <summary>Перемальовує обидва аркуші поверх наявних (ті самі .meta і нарізка) — після зміни розмірів наконечника.</summary>
        public static void RebuildAll()
        {
            foreach (string color in new[] { "Blue", "Red" })
            {
                Build(Torch + color + "/Torch_" + color + ".png", SheetPath(color));
                AssetDatabase.ImportAsset(SheetPath(color), ImportAssetOptions.ForceUpdate);
            }
        }

        private static void Build(string src, string dst)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(src)));
            Color32[] px = tex.GetPixels32();
            for (int cy = 0; cy < tex.height / Cell; cy++)
            for (int cx = 0; cx < tex.width / Cell; cx++)
            {
                SpearCell(px, tex.width, cx * Cell, cy * Cell);
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(dst), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // Одна клітинка: прибрати вогонь, іскри й осиротілий контур полум'я; напрям держака — від руки до обмотки факела (там був вогонь);
        // подовжити держак і намалювати наконечник.
        private static void SpearCell(Color32[] px, int w, int x0, int y0)
        {
            var fire = new List<Vector2>();
            var erased = new HashSet<int>();
            for (int y = y0; y < y0 + Cell; y++)
            for (int x = x0; x < x0 + Cell; x++)
            {
                int i = y * w + x;
                if (px[i].a < 128) continue;
                if (IsFire(px[i])) fire.Add(new Vector2(x, y));
                if (IsFire(px[i]) || Same(px[i], Ember)) { px[i] = default; erased.Add(i); }
            }
            RemoveOrphanInk(px, w, x0, y0, erased);
            if (fire.Count == 0) return;
            var wrap = new List<Vector2>();
            var skin = new List<Vector2>();
            for (int y = y0; y < y0 + Cell; y++)
            for (int x = x0; x < x0 + Cell; x++)
            {
                Color32 c = px[y * w + x];
                if (c.a < 128) continue;
                if (Same(c, Wrap)) wrap.Add(new Vector2(x, y));
                else if (Same(c, Skin) || Same(c, SkinLight)) skin.Add(new Vector2(x, y));
            }
            if (wrap.Count == 0) return;                                  // кадр без факела — без списа
            Vector2 wrapC = Centroid(wrap);
            var hand = new List<Vector2>();
            foreach (Vector2 q in skin)
            {
                float d = Vector2.Distance(q, wrapC);
                if (d > HandMin && d < HandMax) hand.Add(q);
            }
            if (hand.Count == 0) return;
            Vector2 axis = (wrapC - Centroid(hand)).normalized;
            float far = float.MinValue;
            foreach (Vector2 q in wrap) far = Mathf.Max(far, Vector2.Dot(q - wrapC, axis));
            Vector2 tip = wrapC + axis * (far + 1f);
            for (float t = 0f; t <= ShaftExtra; t += 0.5f) Plot(px, w, x0, y0, tip + axis * t, WoodC, 1);
            DrawHead(px, w, x0, y0, tip + axis * ShaftExtra, axis);
        }

        // Контур полум'я лишається «волосинками» чорнила: прибрати чорнило, що торкалось стертого вогню і не торкається жодного кольорового пікселя.
        private static void RemoveOrphanInk(Color32[] px, int w, int x0, int y0, HashSet<int> erased)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var drop = new List<int>();
                for (int y = y0 + 1; y < y0 + Cell - 1; y++)
                for (int x = x0 + 1; x < x0 + Cell - 1; x++)
                {
                    int i = y * w + x;
                    if (px[i].a < 128 || !Same(px[i], InkC)) continue;
                    bool nearErased = false, nearColour = false;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int j = (y + dy) * w + x + dx;
                        if (erased.Contains(j)) nearErased = true;
                        else if (px[j].a >= 128 && !Same(px[j], InkC)) nearColour = true;
                    }
                    if (nearErased && !nearColour) drop.Add(i);   // другий прохід — чорнило, що торкалось щойно стертого
                }
                foreach (int i in drop) { px[i] = default; erased.Add(i); }
            }
        }

        private static Vector2 Centroid(List<Vector2> pts)
        {
            Vector2 m = Vector2.zero;
            foreach (Vector2 p in pts) m += p;
            return m / pts.Count;
        }

        // Наконечник-листок довжиною HeadLength і напівшириною HeadHalfWidth уздовж axis; контур чорнилом.
        private static void DrawHead(Color32[] px, int w, int x0, int y0, Vector2 baseP, Vector2 axis)
        {
            Vector2 n = new Vector2(-axis.y, axis.x);
            var head = new HashSet<Vector2Int>();
            for (float t = 0f; t <= HeadLength; t += 0.25f)
            {
                float half = t < HeadLength * 0.35f ? HeadHalfWidth * t / (HeadLength * 0.35f) : HeadHalfWidth * (HeadLength - t) / (HeadLength * 0.65f);
                for (float s = -half; s <= half; s += 0.25f)
                {
                    Vector2 p = baseP + axis * t + n * s;
                    head.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
                }
            }
            foreach (Vector2Int p in head)
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var q = new Vector2Int(p.x + dx, p.y + dy);
                if (!head.Contains(q)) Plot(px, w, x0, y0, q, InkC, 2);
            }
            foreach (Vector2Int p in head)
            {
                float side = Vector2.Dot(new Vector2(p.x, p.y) - baseP, n);
                Plot(px, w, x0, y0, p, side > 0.6f ? SteelLight : side < -0.6f ? SteelDark : SteelMid, 3);
            }
        }

        private static void Plot(Color32[] px, int w, int x0, int y0, Vector2 p, Color32 c, int layer) =>
            Plot(px, w, x0, y0, new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)), c, layer);

        // layer: 1 — держак (лише на порожньому), 2 — контур (не поверх фігури), 3 — метал (завжди).
        private static void Plot(Color32[] px, int w, int x0, int y0, Vector2Int p, Color32 c, int layer)
        {
            if (p.x < x0 || p.y < y0 || p.x >= x0 + Cell || p.y >= y0 + Cell) return;
            int i = p.y * w + p.x;
            if (layer < 3 && px[i].a >= 128) return;
            px[i] = c;
        }

        private static bool IsFire(Color32 c) => Same(c, FireWhite) || Same(c, FireYellow) || Same(c, FireOrange);

        private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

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
