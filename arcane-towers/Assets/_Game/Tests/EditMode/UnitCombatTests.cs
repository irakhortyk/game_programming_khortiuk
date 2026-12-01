// ============================================================
// Клас: UnitCombatTests
// Відповідальність: перевіряє поведінку юніта в бою через BattleLoop.Step: йде до цілі в огляді, б'є в радіусі з темпом 100 / 1,2 с, Воїн ігнорує Air,
//   після смерті цілі перевибирає, тримає ціль до sightRange × 1,2, Голем-маска б'є лише будівлі, смерть юніта.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); TestArena; FakeTarget як вороги. Воїн і цілі стоять у центрі (0; −3…1) —
//   поза радіусом усіх башт (7,5), щоб башти не псували підрахунок шкоди.
// Ключові правила GDD: §Р5, §Р6 — Воїн 100 шкоди / 1,2 с / радіус 0,8 / огляд 5,5; Ground|Building.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class UnitCombatTests
    {
        private const float Eps = 0.0001f;
        private static readonly Vector2 Spawn = new Vector2(0f, -3f);
        private static readonly Vector2 MeleeSpot = new Vector2(0f, -2.2f);   // 0,8 − 0,35 = 0,45 ≤ 0,8 — у радіусі

        private TestArena _arena;
        private Unit _unit;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _unit = _arena.SpawnUnit(_arena.WarriorData, Team.Player, LaneId.Left, Spawn);
        }

        [TearDown]
        public void TearDown()
        {
            _arena.Destroy();
        }

        private FakeTarget Enemy(int id, Vector2 pos, TargetKind kind = TargetKind.Ground)
        {
            var t = new FakeTarget(id, Team.Enemy, kind, pos);
            UnitRegistry.Register(t);
            return t;
        }

        private void Run(float dt, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                _arena.Loop.Step(dt);
            }
        }

        [Test]
        public void Moving_TargetInSightOutOfRange_ChasesIt()
        {
            FakeTarget enemy = Enemy(1, new Vector2(0f, -0.5f));       // 2,5 тайла: в огляді 5,5, поза радіусом 0,8; свій бік річки — прямо

            _arena.Loop.Step(0.5f);

            Assert.AreSame(enemy, _unit.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Moving, _unit.State);
            Assert.AreEqual(-2.5f, _unit.Position.y, Eps);              // пішов до цілі зі швидкістю 1,0
        }

        [Test]
        public void InRange_SwitchesToAttacking_AndDeals100Every1_2s()
        {
            FakeTarget enemy = Enemy(1, MeleeSpot);

            _arena.Loop.Step(1.2f);
            Assert.AreEqual(UnitState.Attacking, _unit.State);
            Assert.AreEqual(0f, enemy.DamageTaken, Eps);               // перший крок — лише перехід у стан

            Run(1.2f, 5);
            Assert.AreEqual(500f, enemy.DamageTaken, Eps);             // удар на кожному кроці 1,2 с
            Assert.AreEqual(Spawn, _unit.Position);                    // у бою не рухається
        }

        [Test]
        public void Warrior_IgnoresAirTarget()
        {
            FakeTarget drone = Enemy(1, MeleeSpot, TargetKind.Air);

            Run(0.5f, 4);

            Assert.IsNull(_unit.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Moving, _unit.State);
            Assert.AreEqual(0f, drone.DamageTaken, Eps);
        }

        [Test]
        public void TargetDies_RetargetsNextOne()
        {
            FakeTarget first = Enemy(1, MeleeSpot);
            FakeTarget second = Enemy(2, new Vector2(0f, 1f));          // 4 тайли — в огляді
            Run(1.2f, 2);
            Assert.AreEqual(100f, first.DamageTaken, Eps);

            first.IsAlive = false;
            _arena.Loop.Step(0.1f);

            Assert.AreSame(second, _unit.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Moving, _unit.State);             // друга поза радіусом — іде до неї
        }

        [Test]
        public void HoldsTargetUpTo1_2Sight_ThenDrops()
        {
            FakeTarget enemy = Enemy(1, MeleeSpot);
            _arena.Loop.Step(0.1f);
            Assert.AreSame(enemy, _unit.Combat.CurrentTarget);

            enemy.Position = new Vector2(0f, 3.5f);                     // 6,5 ≤ 5,5 × 1,2 = 6,6 — тримаємо
            _arena.Loop.Step(0.1f);
            Assert.AreSame(enemy, _unit.Combat.CurrentTarget);

            enemy.Position = new Vector2(0f, 3.8f);                     // 6,8 > 6,6 — відпускаємо; в огляді 5,5 її вже нема
            _arena.Loop.Step(0.1f);
            Assert.IsNull(_unit.Combat.CurrentTarget);
        }

        [Test]
        public void GolemMask_AttacksOnlyBuildings()
        {
            UnitData golem = Object.Instantiate(_arena.WarriorData);
            golem.targets = TargetMask.Building;
            Unit unit = _arena.SpawnUnit(golem, Team.Player, LaneId.Left, new Vector2(0f, -1f));
            Enemy(1, new Vector2(0f, -0.2f));                           // юніт упритул — не ціль
            FakeTarget tower = Enemy(2, new Vector2(0f, 2f), TargetKind.Building);

            _arena.Loop.Step(0.1f);

            Assert.AreSame(tower, unit.Combat.CurrentTarget);
            Object.DestroyImmediate(golem);
        }

        [Test]
        public void Death_SetsDead_UnregistersAndRaisesUnitDiedOnce()
        {
            int died = 0;
            GameEvents.UnitDied += u => died++;
            Enemy(1, MeleeSpot);

            _unit.TakeDamage(_arena.WarriorData.maxHp);
            _unit.TakeDamage(10f);
            Run(1.2f, 3);

            Assert.AreEqual(UnitState.Dead, _unit.State);
            Assert.IsFalse(_unit.IsAlive);
            Assert.AreEqual(1, died);
            Assert.AreEqual(7, UnitRegistry.All.Count);                 // 6 башт + ворог; юніта нема
            Assert.AreEqual(7, _arena.Loop.Count, "6 споруд + SpellCaster, юніт знято");
        }
    }
}
