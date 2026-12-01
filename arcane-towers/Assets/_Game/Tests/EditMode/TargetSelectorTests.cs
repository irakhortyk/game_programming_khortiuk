// ============================================================
// Клас: TargetSelectorTests
// Відповідальність: перевіряє правило §Р5 у TargetSelector.FindBest (свої, мертві, маска, sightRange, радіус цілі, рівна відстань) і IsInAttackRange.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); FakeTarget як ціль; без UnitRegistry і без сцени.
// Ключові правила GDD: §Р5 — відстань = між центрами − радіус цілі; за рівності — менший InstanceId; Голем лише Building; Воїн не бачить Air.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class TargetSelectorTests
    {
        private const TargetMask WarriorMask = TargetMask.Ground | TargetMask.Building;
        private const TargetMask GolemMask = TargetMask.Building;
        private const float Sight = 5.5f;
        private static readonly Vector2 From = Vector2.zero;

        private static FakeTarget Enemy(int id, float x, float y, TargetKind kind = TargetKind.Ground, float radius = 0f)
        {
            return new FakeTarget(id, Team.Enemy, kind, new Vector2(x, y), radius);
        }

        private static ITargetable Find(TargetMask mask, params ITargetable[] candidates)
        {
            return TargetSelector.FindBest(From, Team.Player, mask, Sight, new List<ITargetable>(candidates));
        }

        [Test]
        public void FindBest_ReturnsNearestEnemy()
        {
            FakeTarget far = Enemy(1, 3f, 0f);
            FakeTarget near = Enemy(2, 1f, 0f);

            Assert.AreSame(near, Find(WarriorMask, far, near));
        }

        [Test]
        public void FindBest_IgnoresOwnTeam()
        {
            FakeTarget ally = new FakeTarget(1, Team.Player, TargetKind.Ground, new Vector2(1f, 0f));
            FakeTarget enemy = Enemy(2, 3f, 0f);

            Assert.AreSame(enemy, Find(WarriorMask, ally, enemy));
        }

        [Test]
        public void FindBest_IgnoresDead()
        {
            FakeTarget dead = Enemy(1, 1f, 0f);
            dead.IsAlive = false;
            FakeTarget alive = Enemy(2, 3f, 0f);

            Assert.AreSame(alive, Find(WarriorMask, dead, alive));
        }

        [Test]
        public void FindBest_WarriorMask_IgnoresAir()
        {
            FakeTarget drone = Enemy(1, 1f, 0f, TargetKind.Air);
            FakeTarget ground = Enemy(2, 3f, 0f);

            Assert.AreSame(ground, Find(WarriorMask, drone, ground));
        }

        [Test]
        public void FindBest_GolemMask_PicksBuildingOnly()
        {
            FakeTarget nearUnit = Enemy(1, 1f, 0f);
            FakeTarget farTower = Enemy(2, 4f, 0f, TargetKind.Building);

            Assert.AreSame(farTower, Find(GolemMask, nearUnit, farTower));
        }

        [Test]
        public void FindBest_OutOfSight_ReturnsNull()
        {
            FakeTarget tooFar = Enemy(1, Sight + 0.5f, 0f);

            Assert.IsNull(Find(WarriorMask, tooFar));
        }

        [Test]
        public void FindBest_EmptyCandidates_ReturnsNull()
        {
            Assert.IsNull(Find(WarriorMask));
        }

        [Test]
        public void FindBest_EqualDistance_PrefersLowerInstanceId()
        {
            FakeTarget idSeven = Enemy(7, 3f, 0f);
            FakeTarget idTwo = Enemy(2, 0f, 3f);

            Assert.AreSame(idTwo, Find(WarriorMask, idSeven, idTwo));
            Assert.AreSame(idTwo, Find(WarriorMask, idTwo, idSeven));   // порядок у списку не впливає
        }

        [Test]
        public void FindBest_TargetRadius_ShortensDistance()
        {
            FakeTarget thin = Enemy(1, 3f, 0f);                 // до краю 3,0
            FakeTarget fat = Enemy(2, 4f, 0f, radius: 1.5f);    // до краю 2,5

            Assert.AreSame(fat, Find(WarriorMask, thin, fat));
        }

        [Test]
        public void FindBest_TargetRadius_BringsIntoSight()
        {
            FakeTarget tower = Enemy(1, Sight + 0.5f, 0f, TargetKind.Building, radius: 1f);   // центр за межею, край — 5,0

            Assert.AreSame(tower, Find(WarriorMask, tower));
        }

        [Test]
        public void IsInAttackRange_UsesBothRadii()
        {
            FakeTarget tower = Enemy(1, 2f, 0f, TargetKind.Building, radius: 0.75f);

            // 2,0 − 0,35 − 0,75 = 0,9 ≤ 1,0
            Assert.IsTrue(TargetSelector.IsInAttackRange(From, 0.35f, tower, 1f));
            // 2,0 − 0,35 − 0,75 = 0,9 > 0,8
            Assert.IsFalse(TargetSelector.IsInAttackRange(From, 0.35f, tower, 0.8f));
        }
    }
}
