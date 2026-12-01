// ============================================================
// Клас: TowerTests
// Відповідальність: перевіряє Tower через BattleLoop.Step: темп 90 шкоди кожні 0,8 с (незалежно від dt), радіус, маска Ground|Air, події, смерть.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); TowerData створюється в тесті (CreateInstance), ціль — FakeTarget у UnitRegistry.
// Ключові правила GDD: §Р5 — башта б'є Ground|Air, не Building; §Р6 — 90 шкоди / 0,8 с / радіус 7,5.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class TowerTests
    {
        private const float Damage = 90f;
        private const float Interval = 0.8f;
        private const float Range = 7.5f;
        private const float BodyRadius = 0.75f;
        private const float Eps = 0.0001f;

        private GameObject _loopGo;
        private GameObject _towerGo;
        private BattleLoop _loop;
        private Tower _tower;
        private TowerData _data;

        [SetUp]
        public void SetUp()
        {
            UnitRegistry.Clear();
            GameEvents.ClearAll();
            _data = ScriptableObject.CreateInstance<TowerData>();
            _data.maxHp = 1500f;
            _data.damage = Damage;
            _data.attackInterval = Interval;
            _data.attackRange = Range;
            _data.bodyRadius = BodyRadius;
            _data.targets = TargetMask.Ground | TargetMask.Air;
            _loopGo = new GameObject("Loop");
            _loop = _loopGo.AddComponent<BattleLoop>();
            _towerGo = new GameObject("Tower");
            _towerGo.transform.position = new Vector3(5.5f, -9.5f, 0f);
            _tower = _towerGo.AddComponent<Tower>();
            _tower.Init(_data, Team.Player, LaneId.Right, _loop);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_towerGo);
            Object.DestroyImmediate(_loopGo);
            Object.DestroyImmediate(_data);
            UnitRegistry.Clear();
            GameEvents.ClearAll();
        }

        // Ворог на відстані dy по вертикалі від центру башти, радіус 0.
        private FakeTarget EnemyAt(float dy, TargetKind kind = TargetKind.Ground)
        {
            Vector2 pos = (Vector2)_towerGo.transform.position + new Vector2(0f, dy);
            var target = new FakeTarget(1, Team.Enemy, kind, pos);
            UnitRegistry.Register(target);
            return target;
        }

        private void Run(float dt, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                _loop.Step(dt);
            }
        }

        [Test]
        public void Init_RegistersAndFillsHealth()
        {
            Assert.AreEqual(1, UnitRegistry.All.Count);
            Assert.AreSame(_tower, UnitRegistry.All[0]);
            Assert.AreEqual(1, _loop.Count);
            Assert.IsTrue(_tower.IsAlive);
            Assert.AreEqual(1500f, _tower.Health.Current, Eps);
            Assert.AreEqual(TargetKind.Building, _tower.Kind);
            Assert.AreEqual(LaneId.Right, _tower.Lane);
            Assert.IsFalse(_tower.IsFortress);
        }

        [Test]
        public void Tick_Deals90Every0_8s()
        {
            FakeTarget enemy = EnemyAt(3f);

            Run(Interval, 10);                       // 8 с кроками 0,8 — постріл на кожному кроці

            Assert.AreEqual(Damage * 10f, enemy.DamageTaken, Eps);
        }

        [Test]
        public void Tick_RateDoesNotDependOnStepSize()
        {
            FakeTarget enemy = EnemyAt(3f);

            Run(Interval * 0.5f, 20);                // ті самі 8 с кроками 0,4

            Assert.AreEqual(Damage * 10f, enemy.DamageTaken, Eps);
        }

        [Test]
        public void Tick_RangeCountsFromBodyEdge()
        {
            FakeTarget outside = EnemyAt(Range + BodyRadius + 0.1f);   // 8,35 − 0,75 = 7,6 > 7,5
            Run(Interval, 5);
            Assert.AreEqual(0f, outside.DamageTaken, Eps);

            UnitRegistry.Clear();
            FakeTarget inside = EnemyAt(Range + BodyRadius - 0.1f);    // 8,15 − 0,75 = 7,4 ≤ 7,5
            Run(Interval, 1);
            Assert.AreEqual(Damage, inside.DamageTaken, Eps);
        }

        [Test]
        public void Tick_AirIsAttacked_BuildingIgnored()
        {
            FakeTarget drone = EnemyAt(3f, TargetKind.Air);
            FakeTarget building = EnemyAt(2f, TargetKind.Building);

            Run(Interval, 1);

            Assert.AreEqual(Damage, drone.DamageTaken, Eps);
            Assert.AreEqual(0f, building.DamageTaken, Eps);
        }

        [Test]
        public void Tick_RaisesAttackPerformed()
        {
            int attacks = 0;
            GameEvents.AttackPerformed += (attacker, target) => { if (ReferenceEquals(attacker, _tower)) attacks++; };
            EnemyAt(3f);

            Run(Interval, 3);

            Assert.AreEqual(3, attacks);
        }

        [Test]
        public void Death_UnregistersRaisesOnceAndStopsShooting()
        {
            int destroyed = 0;
            GameEvents.TowerDestroyed += tower => destroyed++;
            FakeTarget enemy = EnemyAt(3f);

            _tower.TakeDamage(_data.maxHp);
            _tower.TakeDamage(10f);
            Run(Interval, 5);

            Assert.IsFalse(_tower.IsAlive);
            Assert.AreEqual(1, destroyed);
            Assert.AreEqual(0, _loop.Count);
            Assert.AreEqual(1, UnitRegistry.All.Count);       // лишилась тільки фейкова ціль
            Assert.AreSame(enemy, UnitRegistry.All[0]);
            Assert.AreEqual(0f, enemy.DamageTaken, Eps);
        }
    }
}
