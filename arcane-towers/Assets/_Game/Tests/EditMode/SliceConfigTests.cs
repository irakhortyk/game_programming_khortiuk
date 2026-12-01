// ============================================================
// Клас: SliceConfigTests
// Відповідальність: перевіряє результат E4-T2 у стані репозиторію: SliceConfig.asset існує і кожен шлях є на диску; кожен аркуш
//   імпортовано як Multiple і після нарізки є ≥ 1 спрайт на кожен описаний рядок; правила імпорту Tiny Swords (Point, 64 PPU,
//   без компресії; E8-T2: світовий арт з mipmap, UI/ — без) застосовані; правило імен {prefix}_{row}_{col}.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). Читає AssetDatabase, нічого не змінює.
// Ключові правила GDD: §Р9.
// ============================================================
using System.IO;
using ArcaneTowers.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class SliceConfigTests
    {
        private static SliceConfig Load()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            Assert.IsNotNull(cfg, "немає " + SliceConfig.AssetPath + " — Tools → Arcane Towers → Create Slice Config");
            return cfg;
        }

        [Test]
        public void SpriteName_IsPrefixRowCol()
        {
            Assert.AreEqual("Warrior_Blue_2_5", SliceConfig.SpriteName("Warrior_Blue", 2, 5));
        }

        [Test]
        public void Config_HasEntries_AllPathsExist()
        {
            SliceConfig cfg = Load();
            Assert.Greater(cfg.entries.Count, 0);
            foreach (SliceEntry e in cfg.entries)
            {
                Assert.IsTrue(File.Exists(e.path), e.path);
                Assert.IsFalse(string.IsNullOrEmpty(e.prefix), e.path);
                Assert.Greater(e.cellW, 0, e.path);
                Assert.Greater(e.cellH, 0, e.path);
            }
        }

        [Test]
        public void EverySheet_IsMultiple_EachRowHasSprites()
        {
            SliceConfig cfg = Load();
            foreach (SliceEntry e in cfg.entries)
            {
                var importer = AssetImporter.GetAtPath(e.path) as TextureImporter;
                Assert.IsNotNull(importer, e.path);
                Assert.AreEqual(SpriteImportMode.Multiple, importer.spriteImportMode, e.path);
                Object[] reps = AssetDatabase.LoadAllAssetRepresentationsAtPath(e.path);
                Assert.Greater(CountSprites(reps), 0, e.path);
                foreach (SliceRow row in e.rows)
                    Assert.IsTrue(HasRow(reps, e.prefix, row.rowIndex), e.prefix + " рядок " + row.rowIndex + " (" + row.animName + ")");
            }
        }

        [Test]
        public void ImportRules_TinySwords_PointUncompressedPpu64()
        {
            SliceConfig cfg = Load();
            var importer = AssetImporter.GetAtPath(cfg.entries[0].path) as TextureImporter;
            Assert.IsNotNull(importer);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(64f, importer.spritePixelsPerUnit);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsTrue(importer.mipmapEnabled, "E8-T2: світовий піксель-арт з mipmap (без них трава й юніти «рябіють» при масштабі ≈ 0,5)");
        }

        [Test]
        public void ImportRules_TinySwordsUi_NoMipmaps()
        {
            var importer = AssetImporter.GetAtPath("Assets/ThirdParty/TinySwords_CC0/UI/Banners/Carved_9Slides.png") as TextureImporter;
            Assert.IsNotNull(importer);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.IsFalse(importer.mipmapEnabled, "UI малюється uGUI ≈ 1:1 — mipmap не потрібні");
        }

        private static int CountSprites(Object[] reps)
        {
            int n = 0;
            foreach (Object o in reps) if (o is Sprite) n++;
            return n;
        }

        private static bool HasRow(Object[] reps, string prefix, int row)
        {
            string start = prefix + "_" + row + "_";
            foreach (Object o in reps)
                if (o is Sprite && o.name.StartsWith(start)) return true;
            return false;
        }
    }
}
