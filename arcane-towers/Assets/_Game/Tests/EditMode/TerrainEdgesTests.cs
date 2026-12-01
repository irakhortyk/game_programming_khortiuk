// ============================================================
// Клас: TerrainEdgesTests
// Відповідальність: перевіряє чистий вибір тайла рельєфу за сусідами (TerrainEdges.Pick) і переведення ArenaConfig у клітинки (ArenaCells):
//   середина/краї/кути плями, смужки з кінцями, одиночний тайл; межі арени 18×32, рядки річки, колонки доріг ±5,5 → −6 і 5.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). TestData.MakeConfig.
// Ключові правила GDD: §Р4.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Editor;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class TerrainEdgesTests
    {
        [Test]
        public void Pick_Blob_CenterEdgesCorners()
        {
            Assert.AreEqual(new Vector2Int(1, 1), TerrainEdges.Pick(true, true, true, true), "центр");
            Assert.AreEqual(new Vector2Int(0, 1), TerrainEdges.Pick(false, true, true, true), "верхній край");
            Assert.AreEqual(new Vector2Int(2, 1), TerrainEdges.Pick(true, false, true, true), "нижній край");
            Assert.AreEqual(new Vector2Int(1, 0), TerrainEdges.Pick(true, true, false, true), "лівий край");
            Assert.AreEqual(new Vector2Int(1, 2), TerrainEdges.Pick(true, true, true, false), "правий край");
            Assert.AreEqual(new Vector2Int(0, 0), TerrainEdges.Pick(false, true, false, true), "верхній лівий кут");
            Assert.AreEqual(new Vector2Int(2, 2), TerrainEdges.Pick(true, false, true, false), "нижній правий кут");
        }

        [Test]
        public void Pick_Strips_AndSingle()
        {
            Assert.AreEqual(new Vector2Int(0, 3), TerrainEdges.Pick(false, true, false, false), "вертикальна: верх");
            Assert.AreEqual(new Vector2Int(1, 3), TerrainEdges.Pick(true, true, false, false), "вертикальна: середина");
            Assert.AreEqual(new Vector2Int(2, 3), TerrainEdges.Pick(true, false, false, false), "вертикальна: низ");
            Assert.AreEqual(new Vector2Int(3, 0), TerrainEdges.Pick(false, false, false, true), "горизонтальна: лівий кінець");
            Assert.AreEqual(new Vector2Int(3, 1), TerrainEdges.Pick(false, false, true, true), "горизонтальна: середина");
            Assert.AreEqual(new Vector2Int(3, 2), TerrainEdges.Pick(false, false, true, false), "горизонтальна: правий кінець");
            Assert.AreEqual(new Vector2Int(3, 3), TerrainEdges.Pick(false, false, false, false), "одиночний");
        }

        [Test]
        public void ArenaCells_Bounds_River_Roads()
        {
            ArenaConfig cfg = TestData.MakeConfig();
            var c = new ArenaCells(cfg);
            Assert.AreEqual(-9, c.MinX);
            Assert.AreEqual(8, c.MaxX);
            Assert.AreEqual(-16, c.MinY);
            Assert.AreEqual(15, c.MaxY);
            Assert.AreEqual(-1, c.RiverMinRow);
            Assert.AreEqual(0, c.RiverMaxRow);
            Assert.IsTrue(c.IsRiver(-1) && c.IsRiver(0));
            Assert.IsFalse(c.IsRiver(1) || c.IsRiver(-2));
            Assert.IsTrue(c.IsGrass(0, 5));
            Assert.IsFalse(c.IsGrass(0, 0), "річка — не трава");
            Assert.IsFalse(c.IsGrass(9, 5), "поза ареною");
            Assert.AreEqual(5, ArenaCells.ColumnOf(cfg.rightLaneX));
            Assert.AreEqual(-6, ArenaCells.ColumnOf(cfg.leftLaneX));
            Object.DestroyImmediate(cfg);
        }
    }
}
