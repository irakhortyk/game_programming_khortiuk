// ============================================================
// Клас: ClusterFinderTests
// Відповідальність: перевіряє ClusterFinder.BestCluster: порожньо → false; купа з 3 + 1 далеко → центр у купі, count 3, сумарна ціна; малий радіус → найдорожчий
//   одинак; за рівної ціни — більша кількість.
// Хто викликає / від чого залежить: Unity Test Runner; лише UnitSnapshot.
// Ключові правила GDD: §8 «використовує заклинання проти груп військ»; радіус Вогняної кулі 2,5.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class ClusterFinderTests
    {
        private const float Radius = 2.5f;

        private static UnitSnapshot Unit(float x, float y, int cost)
        {
            return new UnitSnapshot { position = new Vector2(x, y), kind = TargetKind.Ground, hp = 100f, maxHp = 100f, cost = cost };
        }

        [Test]
        public void Empty_ReturnsFalse()
        {
            Assert.IsFalse(ClusterFinder.BestCluster(new List<UnitSnapshot>(), Radius, out Vector2 center, out int count, out float cost));
            Assert.AreEqual(0, count);
            Assert.AreEqual(0f, cost);
        }

        [Test]
        public void ThreeTogether_OneFar_FindsTheThree()
        {
            var units = new List<UnitSnapshot>
            {
                Unit(0f, 0f, 3), Unit(1f, 0.5f, 3), Unit(-1f, 0.5f, 4),   // купа
                Unit(6f, 6f, 5)                                             // далеко, хоч і дорожчий
            };
            Assert.IsTrue(ClusterFinder.BestCluster(units, Radius, out Vector2 center, out int count, out float cost));
            Assert.AreEqual(3, count);
            Assert.AreEqual(10f, cost);
            Assert.LessOrEqual(Vector2.Distance(center, Vector2.zero), 1.2f, "центр — один із трьох");
        }

        [Test]
        public void TinyRadius_PicksMostExpensiveSingle()
        {
            var units = new List<UnitSnapshot> { Unit(0f, 0f, 3), Unit(3f, 0f, 5), Unit(6f, 0f, 4) };
            Assert.IsTrue(ClusterFinder.BestCluster(units, 0.1f, out Vector2 center, out int count, out float cost));
            Assert.AreEqual(1, count);
            Assert.AreEqual(5f, cost);
            Assert.AreEqual(new Vector2(3f, 0f), center);
        }

        [Test]
        public void EqualCost_PrefersMoreUnits()
        {
            var units = new List<UnitSnapshot> { Unit(0f, 0f, 2), Unit(1f, 0f, 2), Unit(10f, 0f, 4) };   // 2+2 = 4 проти одинака за 4
            Assert.IsTrue(ClusterFinder.BestCluster(units, Radius, out Vector2 center, out int count, out float cost));
            Assert.AreEqual(2, count);
            Assert.AreEqual(4f, cost);
            Assert.Less(center.x, 5f);
        }
    }
}
