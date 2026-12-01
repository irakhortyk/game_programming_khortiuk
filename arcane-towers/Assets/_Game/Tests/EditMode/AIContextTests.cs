// ============================================================
// Клас: AIContextTests
// Відповідальність: перевіряє AIContext.Build на TestArena: свої/ворожі юніти з ціною з колоди, споруди в реєстрі пропущені, HP і позиції башт, OwnDefencePoint.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena, GameManager, TestData.MakeRules.
// Ключові правила GDD: §8 — знімок ситуації для ШІ.
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class AIContextTests
    {
        private TestArena _arena;
        private MatchRulesData _rules;
        private GameManager _gm;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _rules = TestData.MakeRules(5f);
            _gm = _arena.Root.AddComponent<GameManager>();
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 1);
            _gm.StartMatch();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
            _arena.Destroy();
        }

        [Test]
        public void Build_SplitsUnitsByTeam_WithCardCost_SkipsBuildings()
        {
            _arena.SpawnUnit(_arena.WarriorData, Team.Enemy, LaneId.Left, new Vector2(-5.5f, 8f));
            _arena.SpawnUnit(_arena.WarriorData, Team.Player, LaneId.Left, new Vector2(-5.5f, -8f));
            _arena.SpawnUnit(_arena.WarriorData, Team.Player, LaneId.Right, new Vector2(5.5f, -8f)).TakeDamage(450f);
            AIContext c = AIContext.Build(_gm.Enemy, _gm.Player, _arena.Context, _gm);
            Assert.AreEqual(Team.Enemy, c.Team);
            Assert.AreEqual(1, c.Own.Count);
            Assert.AreEqual(2, c.Enemies.Count);
            Assert.AreEqual(3, c.Own[0].cost, "ціна Воїна з колоди");
            Assert.AreEqual(0.5f, c.Enemies[1].HpFraction, 1e-4f);
            Assert.AreEqual(4, c.Hand.Count);
            Assert.AreEqual(5f, c.Energy);
        }

        [Test]
        public void Build_TowerHpAndPositions_DefencePointFallsBackToFortress()
        {
            _arena.EnemyTowers[0].TakeDamage(99999f);              // ліва башта ворога (сторона ШІ) мертва
            AIContext c = AIContext.Build(_gm.Enemy, _gm.Player, _arena.Context, _gm);
            Assert.AreEqual(0f, c.OwnTowerHp[0]);
            Assert.AreEqual(1500f, c.OwnTowerHp[1]);
            Assert.AreEqual(1500f, c.EnemyTowerHp[0]);
            Assert.AreEqual(3000f, c.OwnFortressHp);
            Assert.AreEqual(1500f, c.OwnTowerMaxHp[0], "максимум лишається і в мертвої");
            Assert.AreEqual(1500f, c.EnemyTowerMaxHp[1]);
            Assert.AreEqual(new Vector2(5.5f, 9.5f), c.OwnTowerPos[1]);
            Assert.AreEqual(new Vector2(0f, 13f), c.OwnDefencePoint(LaneId.Left), "башти нема → фортеця");
            Assert.AreEqual(new Vector2(5.5f, 9.5f), c.OwnDefencePoint(LaneId.Right));
            Assert.AreEqual(-5.5f, c.LaneX(LaneId.Left));
        }
    }
}
