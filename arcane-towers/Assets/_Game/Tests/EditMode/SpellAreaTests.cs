// ============================================================
// Клас: SpellAreaTests
// Відповідальність: перевіряє SpellArea.CollectInRadius на FakeTarget: відстань до краю (Radius цілі), мертві не входять, фільтр команди, фільтр споруд.
// Хто викликає / від чого залежить: Unity Test Runner; FakeTarget.
// Ключові правила GDD: §Р6 — радіуси заклинань; §Р5 — відстань мінус Radius цілі.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class SpellAreaTests
    {
        private static readonly Vector2 Center = new Vector2(1f, -2f);

        private static List<ITargetable> Collect(float radius, Team? onlyTeam, bool includeBuildings, params FakeTarget[] all)
        {
            return SpellArea.CollectInRadius(Center, radius, onlyTeam, includeBuildings, new List<ITargetable>(all));
        }

        [Test]
        public void Radius_MeasuredToTargetEdge()
        {
            var fat = new FakeTarget(1, Team.Enemy, TargetKind.Ground, Center + new Vector2(3f, 0f), 0.75f);   // 3 − 0,75 = 2,25 ≤ 2,5
            var thin = new FakeTarget(2, Team.Enemy, TargetKind.Ground, Center + new Vector2(3f, 0f), 0.3f);   // 3 − 0,3 = 2,7 > 2,5
            List<ITargetable> hit = Collect(2.5f, null, true, fat, thin);
            Assert.AreEqual(1, hit.Count);
            Assert.AreSame(fat, hit[0]);
        }

        [Test]
        public void Dead_Excluded()
        {
            var dead = new FakeTarget(1, Team.Enemy, TargetKind.Ground, Center) { IsAlive = false };
            Assert.AreEqual(0, Collect(2.5f, null, true, dead).Count);
        }

        [Test]
        public void OnlyTeam_Filters_NullMeansAny()
        {
            var p = new FakeTarget(1, Team.Player, TargetKind.Ground, Center);
            var e = new FakeTarget(2, Team.Enemy, TargetKind.Ground, Center);
            Assert.AreEqual(2, Collect(2.5f, null, true, p, e).Count);
            List<ITargetable> enemies = Collect(2.5f, Team.Enemy, true, p, e);
            Assert.AreEqual(1, enemies.Count);
            Assert.AreSame(e, enemies[0]);
        }

        [Test]
        public void IncludeBuildingsFalse_SkipsBuildings()
        {
            var unit = new FakeTarget(1, Team.Enemy, TargetKind.Ground, Center);
            var tower = new FakeTarget(2, Team.Enemy, TargetKind.Building, Center, 0.75f);
            Assert.AreEqual(2, Collect(2.5f, null, true, unit, tower).Count);
            List<ITargetable> unitsOnly = Collect(2.5f, null, false, unit, tower);
            Assert.AreEqual(1, unitsOnly.Count);
            Assert.AreSame(unit, unitsOnly[0]);
        }
    }
}
