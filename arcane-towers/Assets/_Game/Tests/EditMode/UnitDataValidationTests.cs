// ============================================================
// Клас: UnitDataValidationTests
// Відповідальність: перевіряє реальні .asset-и в Data/Units і Data/Cards: цифри здорові (HP, інтервал, дальність ≤ огляд, снаряд у дальніх),
//   маски з §Р5 (Голем — лише Building, Воїн без Air, Дрон — Air і всі цілі), карти посилаються на свої війська з ціною й кількістю з §Р6.
// Хто викликає / від чого залежить: Unity Test Runner; AssetDatabase (EditMode). Асети створює DefaultDataCreator.CreateAll().
// Ключові правила GDD: §Р5, §Р6.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEditor;

namespace ArcaneTowers.Tests
{
    public class UnitDataValidationTests
    {
        private const string UnitsFolder = "Assets/_Game/Data/Units";
        private const string CardsFolder = "Assets/_Game/Data/Cards";
        private const TargetMask All = TargetMask.Ground | TargetMask.Air | TargetMask.Building;

        private static UnitData Unit(string file) => AssetDatabase.LoadAssetAtPath<UnitData>(UnitsFolder + "/" + file + ".asset");
        private static CardData Card(string file) => AssetDatabase.LoadAssetAtPath<CardData>(CardsFolder + "/" + file + ".asset");

        [Test]
        public void AllUnitAssets_HaveSaneNumbers()
        {
            string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { UnitsFolder });
            Assert.GreaterOrEqual(guids.Length, 4, "очікую ≥4 UnitData у " + UnitsFolder);
            foreach (string guid in guids)
            {
                var d = AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.Greater(d.maxHp, 0f, d.name + ".maxHp");
                Assert.Greater(d.attackInterval, 0f, d.name + ".attackInterval");
                Assert.LessOrEqual(d.attackRange, d.sightRange, d.name + ": attackRange ≤ sightRange");
                Assert.Greater(d.moveSpeed, 0f, d.name + ".moveSpeed");
                Assert.Greater(d.bodyRadius, 0f, d.name + ".bodyRadius");
                Assert.AreNotEqual(TargetMask.None, d.targets, d.name + ".targets");
                Assert.AreNotEqual(TargetKind.Building, d.kind, d.name + ": юніт не може бути Building");
                if (d.isRanged)
                {
                    Assert.Greater(d.projectileSpeed, 0f, d.name + ".projectileSpeed");
                }
            }
        }

        [Test]
        public void Golem_TargetsOnlyBuildings()
        {
            Assert.AreEqual(TargetMask.Building, Unit("Golem").targets);
        }

        [Test]
        public void Warrior_DoesNotTargetAir()
        {
            UnitData w = Unit("Warrior");
            Assert.IsFalse(TargetMaskUtil.Allows(w.targets, TargetKind.Air));
            Assert.IsTrue(TargetMaskUtil.Allows(w.targets, TargetKind.Ground));
            Assert.IsTrue(TargetMaskUtil.Allows(w.targets, TargetKind.Building));
        }

        [Test]
        public void Drone_IsAir_TargetsAll()
        {
            UnitData d = Unit("Drone");
            Assert.AreEqual(TargetKind.Air, d.kind);
            Assert.AreEqual(All, d.targets);
        }

        [Test]
        public void Archer_TargetsAll_IsRanged()
        {
            UnitData a = Unit("Archer");
            Assert.AreEqual(All, a.targets);
            Assert.IsTrue(a.isRanged);
        }

        [TestCase("Warrior", 3, 1)]
        [TestCase("Archer", 3, 2)]
        [TestCase("Golem", 5, 1)]
        [TestCase("Drone", 4, 1)]
        public void Card_ReferencesItsUnit_CostAndCountFromGdd(string file, int cost, int count)
        {
            CardData c = Card(file);
            Assert.IsNotNull(c, "нема картки " + file);
            Assert.AreEqual(CardKind.Troop, c.kind);
            Assert.AreSame(Unit(file), c.unit);
            Assert.AreEqual(cost, c.cost);
            Assert.AreEqual(count, c.spawnCount);
        }
    }
}
