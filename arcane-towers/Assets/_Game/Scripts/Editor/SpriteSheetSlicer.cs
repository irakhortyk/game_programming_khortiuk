// ============================================================
// Клас: SpriteSheetSlicer
// Відповідальність: нарізає спрайт-аркуші на кадри кодом через ISpriteEditorDataProvider (пакет com.unity.2d.sprite), без ручного
//   Sprite Editor: сітка cellW×cellH, порожні клітинки (усі пікселі прозорі) пропускаються, імена {prefix}_{row}_{col}, pivot спільний.
//   spriteID наявних спрайтів зберігається за іменем, щоб посилання з анімацій/префабів не губились при повторній нарізці.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Slice All (SliceAll — проходить SliceConfig) або SliceGrid напряму.
//   Пікселі читає з PNG на диску (ImageConversion.LoadImage), тому isReadable імпортера не чіпає. Лише Editor.
// Ключові правила GDD: §Р9 (pivot юнітів знизу по центру; кадри Tiny Swords 192×192).
// ============================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SpriteSheetSlicer
    {
        [MenuItem("Tools/Arcane Towers/Slice All")]
        public static void SliceAllMenu()
        {
            SliceAll();
        }

        /// <summary>Нарізає всі аркуші зі SliceConfig; лог по кожному; повертає загальну кількість спрайтів.</summary>
        public static int SliceAll()
        {
            SliceConfig config = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            if (config == null)
            {
                Debug.LogError("SliceConfig не знайдено: " + SliceConfig.AssetPath + " (Tools → Arcane Towers → Create Slice Config)");
                return 0;
            }
            int total = 0;
            foreach (SliceEntry e in config.entries)
            {
                int n = SliceGrid(e.path, e.cellW, e.cellH, e.pivot, e.prefix);
                Debug.Log("Slice " + e.prefix + ": " + n + " спрайтів (" + e.path + ")");
                total += n;
            }
            Debug.Log("SliceAll: " + total + " спрайтів у " + config.entries.Count + " аркушах");
            return total;
        }

        /// <summary>Нарізає один PNG сіткою; повертає кількість непорожніх клітинок (спрайтів).</summary>
        public static int SliceGrid(string assetPath, int cellW, int cellH, Vector2 pivot, string namePrefix)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Не текстура або не знайдено: " + assetPath);
            importer.spriteImportMode = SpriteImportMode.Multiple;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> oldIds = ExistingIds(provider);

            Texture2D pixels = LoadReadable(assetPath);
            List<SpriteRect> rects = BuildRects(pixels, cellW, cellH, pivot, namePrefix, oldIds);
            Object.DestroyImmediate(pixels);

            provider.SetSpriteRects(rects.ToArray());
            var pairs = new List<SpriteNameFileIdPair>(rects.Count);
            foreach (SpriteRect r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
            return rects.Count;
        }

        private static Dictionary<string, GUID> ExistingIds(ISpriteEditorDataProvider provider)
        {
            var ids = new Dictionary<string, GUID>();
            foreach (SpriteRect r in provider.GetSpriteRects()) ids[r.name] = r.spriteID;
            return ids;
        }

        /// <summary>Рядок 0 — верхній ряд аркуша; Rect у Unity рахується знизу, тому y = висота − (row + 1) × cellH.</summary>
        private static List<SpriteRect> BuildRects(Texture2D tex, int cellW, int cellH, Vector2 pivot, string prefix,
            Dictionary<string, GUID> oldIds)
        {
            Color32[] px = tex.GetPixels32();
            int cols = tex.width / cellW, rows = tex.height / cellH;
            var rects = new List<SpriteRect>();
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
            {
                int x = col * cellW, y = tex.height - (row + 1) * cellH;
                if (!HasOpaquePixel(px, tex.width, x, y, cellW, cellH)) continue;
                string name = SliceConfig.SpriteName(prefix, row, col);
                rects.Add(new SpriteRect
                {
                    name = name,
                    spriteID = oldIds.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                    rect = new Rect(x, y, cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot,
                });
            }
            return rects;
        }

        private static bool HasOpaquePixel(Color32[] px, int texW, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                if (px[y * texW + x].a > 0) return true;
            return false;
        }

        /// <summary>Читає PNG з диска в тимчасову readable-текстуру (GetPixels32 працює незалежно від налаштувань імпорту).</summary>
        private static Texture2D LoadReadable(string assetPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(assetPath)));
            return tex;
        }
    }
}
