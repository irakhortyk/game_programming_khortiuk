// ============================================================
// Клас: ShapeSprites
// Відповідальність: генерує власні прості форми для підказок у світі (E8-T7): кільце з білою смугою і темним краєм чорнилом (кільце команди під
//   юнітом, маркер цілі заклинання), тонке велике кільце (межа радіуса заклинання) і повний диск (заливка радіуса). Білий тонується кольором
//   SpriteRenderer-а, край чорнилом лишається темним — кільце читається і на траві, і на жовтій доріжці. PNG у Art/Generated, ідемпотентно.
//   Плюс рамка вибору картки: прямокутник із заокругленими кутами (9-slice), біла смуга + край чорнилом — тонується золотом.
// Хто викликає / від чого залежить: FeelBuilder (підказка розміщення), UnitPrefabBuilder (кільце команди), CardSlotBuilder (рамка). Лише Editor.
// Ключові правила GDD: §10 — свої/чужі й зона заклинання видно з першого погляду (рецензія E8, пункти 3–4).
// ============================================================
using System.IO;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class ShapeSprites
    {
        public const string Root = "Assets/_Game/Art/Generated";
        public const string RingPath = Root + "/Ring.png";            // 128 px: смуга 14 px + край 4 px — кільце юніта / маркер цілі
        public const string SpellRingPath = Root + "/SpellRing.png";  // 512 px: смуга 14 px + край 4 px — межа радіуса (≈ 7 px на 1080p)
        public const string DiscPath = Root + "/Disc.png";            // 128 px: повний диск — заливка радіуса
        public const string FramePath = Root + "/CardFrame.png";      // 64 px, кути r 16: смуга 6 px + край 2 px, 9-slice 22 px
        public const string DropPath = Root + "/Drop.png";            // E8-T9: піксельна «крапля» 32 px (ціна, енергія, ручка повзунка) замість розмитого кола Kenney
        public const string PuffPath = Root + "/Puff.png";
        public const string HeartPath = Root + "/Heart.png";          // E8-T9: піксельне серце 11×10 (іконка «Лікування», частинки лікування)
        // Рядки зверху вниз: X — чорнило, H — відблиск, W — тіло, S — тінь, . — прозоро. Сірі тони — тонуються кольором лікування.
        private static readonly string[] HeartRows =
        {
            "..XX...XX..", ".XHHX.XWWX.", "XHHWWXWWWWX", "XHWWWWWWWWX", "XWWWWWWWWSX",
            ".XWWWWWWSX.", "..XWWWWSSX.", "...XWWSX...", "....XSX....", ".....X.....",
        };            // E8-T9: піксельний клуб диму 16 px (Point) — замість м'яких плям Kenney
        private const int FrameSize = 64, FrameRadius = 16, FrameSlice = 22;

        /// <summary>Спрайт кільця юніта / маркера (1 одиниця в діаметрі).</summary>
        public static Sprite Ring() => GetOrCreate(RingPath, 128, 14f, 4f);

        /// <summary>Тонке кільце межі заклинання (1 одиниця в діаметрі).</summary>
        public static Sprite SpellRing() => GetOrCreate(SpellRingPath, 512, 14f, 4f);

        /// <summary>Повний білий диск (1 одиниця в діаметрі).</summary>
        public static Sprite Disc() => GetOrCreate(DiscPath, 128, 0f, 0f);

        /// <summary>E8-T9: піксельне коло 32×32 з краєм чорнилом 2 px, відблиском зліва-згори й тінню справа-знизу; біле — тонується; Point.</summary>
        public static Sprite PixelDrop()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DropPath);
            if (sprite != null) return sprite;
            UnitAnimationGenerator.EnsureFolder(Root);
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color ink = GamePalette.Ink;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float shade = dx - dy > 10f ? 0.78f : (dx < -4f && dy > 4f && d < 11f ? 1f : 0.9f);   // тінь / відблиск / тіло
                tex.SetPixel(x, y, d > 15.5f ? Color.clear : d > 13.5f ? ink : new Color(shade, shade, shade, 1f));
            }
            Save(tex, DropPath, 100f);
            var importer = (TextureImporter)AssetImporter.GetAtPath(DropPath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(DropPath);
        }

        /// <summary>E8-T9: піксельне серце за HeartRows (Point, 1 піксель = 1 тексель); сіре тіло тонується кольором лікування.</summary>
        public static Sprite PixelHeart()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
            if (sprite != null) return sprite;
            UnitAnimationGenerator.EnsureFolder(Root);
            int w = HeartRows[0].Length, h = HeartRows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int row = 0; row < h; row++)
            for (int x = 0; x < w; x++)
            {
                char k = HeartRows[row][x];
                Color c = k == 'X' ? GamePalette.Ink : k == 'H' ? Color.white : k == 'W' ? new Color(0.82f, 0.82f, 0.82f) : k == 'S' ? new Color(0.58f, 0.58f, 0.58f) : Color.clear;
                tex.SetPixel(x, h - 1 - row, c);
            }
            Save(tex, HeartPath, w);
            var importer = (TextureImporter)AssetImporter.GetAtPath(HeartPath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
        }

        /// <summary>Піксельний клуб диму 8×8 (рецензія 2: коло 16×16 виглядало як розмитий диск): восьмикутник зі сходинками, темний обідок,
        /// низ-праворуч темніший; білий — тонується; Point, 1 одиниця.</summary>
        public static Sprite Puff()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PuffPath);
            if (sprite != null) return sprite;
            UnitAnimationGenerator.EnsureFolder(Root);
            const int n = 8;
            const float reach = 5.5f;                       // |dx| + |dy| ≤ reach — восьмикутник
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                float d = Mathf.Abs(dx) + Mathf.Abs(dy);
                bool inside = d <= reach;
                bool rim = d > reach - 1.5f || Mathf.Abs(dx) > 3f || Mathf.Abs(dy) > 3f;   // крайній шар пікселів
                float shade = rim ? 0.55f : dx - dy > 1f ? 0.8f : 1f;                       // обідок; тінь знизу-праворуч
                tex.SetPixel(x, y, inside ? new Color(shade, shade, shade, 1f) : Color.clear);
            }
            Save(tex, PuffPath, n);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PuffPath);
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(PuffPath);
        }

        /// <summary>Рамка вибору картки (9-slice із заокругленими кутами, біла — тонується).</summary>
        public static Sprite CardFrame()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
            if (sprite != null) return sprite;
            UnitAnimationGenerator.EnsureFolder(Root);
            var tex = new Texture2D(FrameSize, FrameSize, TextureFormat.RGBA32, false);
            float half = FrameSize * 0.5f;
            for (int y = 0; y < FrameSize; y++)
            for (int x = 0; x < FrameSize; x++)
            {
                // Відстань до краю прямокутника із заокругленими кутами (додатна — всередині).
                float qx = Mathf.Abs(x + 0.5f - half) - (half - FrameRadius), qy = Mathf.Abs(y + 0.5f - half) - (half - FrameRadius);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - FrameRadius;
                tex.SetPixel(x, y, Shade(-outside, 6f, 2f, GamePalette.Ink));
            }
            Save(tex, FramePath, 100f);
            var importer = (TextureImporter)AssetImporter.GetAtPath(FramePath);
            importer.mipmapEnabled = false;                 // UI: без мип-мапів
            importer.spriteBorder = new Vector4(FrameSlice, FrameSlice, FrameSlice, FrameSlice);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
        }

        // band = 0 → суцільний диск; інакше біла смуга шириною band біля краю і край чорнилом edge (зовні й усередині).
        private static Sprite GetOrCreate(string path, int size, float band, float edge)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            UnitAnimationGenerator.EnsureFolder(Root);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            Color ink = GamePalette.Ink;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = r - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));   // відстань від краю всередину
                tex.SetPixel(x, y, Shade(d, band, edge, ink));
            }
            Save(tex, path, size);                          // PPU = розмір: 1 одиниця світу в діаметрі
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // PNG → імпорт як Sprite з мип-мапами (як світ E8-T2: без мерехтіння при зменшенні).
        private static void Save(Texture2D tex, string path, float ppu)
        {
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;   // шаблон 2D за замовчуванням ставить Multiple — тоді 9-slice-межі губляться
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        // Згладжений край 1 px: альфа за відстанню d до зовнішнього краю.
        private static Color Shade(float d, float band, float edge, Color ink)
        {
            float outer = Mathf.Clamp01(d + 0.5f);
            if (band <= 0f) return new Color(1f, 1f, 1f, outer);
            if (d < edge) return new Color(ink.r, ink.g, ink.b, outer);                       // зовнішній край чорнилом
            if (d < edge + band) return Color.white;                                           // смуга — тонується
            float inner = Mathf.Clamp01(edge * 2f + band - d + 0.5f);                          // внутрішній край чорнилом, далі прозоро
            return new Color(ink.r, ink.g, ink.b, inner);
        }
    }
}
