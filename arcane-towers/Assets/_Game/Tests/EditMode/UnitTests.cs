// ============================================================
// Клас: UnitTests
// Відповідальність: перевіряє Unit: Init реєструє й ставить Moving; Tick рухає дорогою зі швидкістю moveSpeed; за 14 с Воїн доходить до мосту.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); TestArena (арена з баштами), Unit без спрайта.
// Ключові правила GDD: §Р6 — Воїн 1,0 тайл/с; п.5 — своєю дорогою до ворожої башти.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class UnitTests
    {
        private static readonly Vector2 Spawn = new Vector2(-TestArena.LaneX, -14f);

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

        [Test]
        public void Init_RegistersAndStartsMoving()
        {
            Assert.AreEqual(UnitState.Moving, _unit.State);
            Assert.AreEqual(TargetKind.Ground, _unit.Kind);
            Assert.AreEqual(Team.Player, _unit.Team);
            Assert.IsTrue(_unit.IsAlive);
            Assert.AreEqual(900f, _unit.Health.Current, 0.0001f);
            Assert.AreEqual(7, UnitRegistry.All.Count);   // 6 башт + юніт
            Assert.AreEqual(8, _arena.Loop.Count, "6 споруд + SpellCaster + юніт");
        }

        [Test]
        public void Tick_MovesUpTheLaneAtMoveSpeed()
        {
            _arena.Loop.Step(0.5f);

            Assert.AreEqual(new Vector2(-TestArena.LaneX, -13.5f), _unit.Position);
        }

        [Test]
        public void Tick_After14s_WarriorIsAtBridge()
        {
            for (int i = 0; i < 140; i++)
            {
                _arena.Loop.Step(0.1f);
            }

            Assert.AreEqual(-TestArena.LaneX, _unit.Position.x, 0.0001f);
            Assert.AreEqual(0f, _unit.Position.y, 0.05f);           // WP_2 — міст; 14 тайлів за 14 с
            Assert.AreEqual(UnitState.Moving, _unit.State);
        }
    }
}
