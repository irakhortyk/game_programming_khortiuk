// ============================================================
// Клас: GameManagerTests
// Відповідальність: перевіряє GameManager на TestArena: Ready → StartMatch → Playing + MatchStarted; таймер; Draw по часу; EnemyWin одразу
//   після смерті фортеці гравця; PlayerWin по часу при 1:0 баштах; зрізи Snapshot; після Ended Tick нічого не змінює; енергія сторін тикає.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena (6 башт з HP 1500/3000), MatchRulesData через CreateInstance.
// Ключові правила GDD: §1 — 240 с; фортеця → кінець одразу; башти → HP → нічия.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class GameManagerTests
    {
        private const float Duration = 240f;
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
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
            _arena.Destroy();
        }

        [Test]
        public void Init_Ready_StartMatch_Playing_RaisesMatchStarted()
        {
            Assert.AreEqual(MatchState.Ready, _gm.State);
            int started = 0;
            GameEvents.MatchStarted += () => started++;
            _gm.StartMatch();
            Assert.AreEqual(MatchState.Playing, _gm.State);
            Assert.AreEqual(1, started);
            Assert.AreEqual(Duration, _gm.TimeLeft);
        }

        [Test]
        public void Tick_CountsDown_StaysPlaying()
        {
            _gm.StartMatch();
            _arena.Loop.Step(1.5f);                            // GameManager зареєстрований у циклі
            Assert.AreEqual(1.5f, _gm.Elapsed, 1e-4f);
            Assert.AreEqual(Duration - 1.5f, _gm.TimeLeft, 1e-4f);
            Assert.AreEqual(MatchState.Playing, _gm.State);
        }

        [Test]
        public void Tick_RegeneratesEnergyOfBothSides()
        {
            _gm.StartMatch();
            _arena.Loop.Step(2f);                              // 0,5/с → +1
            Assert.AreEqual(6f, _gm.Player.Energy.Current, 1e-4f);
            Assert.AreEqual(6f, _gm.Enemy.Energy.Current, 1e-4f);
            Assert.AreEqual(Deck.HandSize, _gm.Player.Deck.Hand.Count);
        }

        [Test]
        public void TimeUp_AllEqual_EndsDraw_ThenTickDoesNothing()
        {
            _gm.StartMatch();
            MatchOutcome received = MatchOutcome.None;
            GameEvents.MatchEnded += o => received = o;
            _gm.TimeLeft = 1f;
            _gm.Tick(2f);
            Assert.AreEqual(MatchState.Ended, _gm.State);
            Assert.AreEqual(MatchOutcome.Draw, _gm.Outcome);
            Assert.AreEqual(MatchOutcome.Draw, received);
            Assert.AreEqual(0f, _gm.TimeLeft);
            _gm.Tick(5f);
            Assert.AreEqual(Duration, _gm.Elapsed, "після Ended час не йде");
        }

        [Test]
        public void PlayerFortressKilled_EndsEnemyWin_Immediately()
        {
            _gm.StartMatch();
            _arena.PlayerFortress.TakeDamage(99999f);
            _gm.Tick(0.1f);
            Assert.AreEqual(MatchOutcome.EnemyWin, _gm.Outcome);
            Assert.AreEqual(MatchState.Ended, _gm.State);
        }

        [Test]
        public void TimeUp_PlayerDestroyedOneTower_PlayerWin()
        {
            _gm.StartMatch();
            _arena.EnemyTowers[0].TakeDamage(99999f);
            _gm.TimeLeft = 0.5f;
            _gm.Tick(1f);
            Assert.AreEqual(MatchOutcome.PlayerWin, _gm.Outcome);
        }

        [Test]
        public void Snapshot_CountsHpAndDestroyedEnemyTowers()
        {
            _gm.StartMatch();
            _arena.EnemyTowers[1].TakeDamage(99999f);
            SideSnapshot p = _gm.Snapshot(Team.Player);
            SideSnapshot e = _gm.Snapshot(Team.Enemy);
            Assert.AreEqual(1, p.towersDestroyedByThisSide);
            Assert.AreEqual(0, e.towersDestroyedByThisSide);
            Assert.AreEqual(1500f * 2 + 3000f, p.totalStructureHp);
            Assert.AreEqual(1500f + 3000f, e.totalStructureHp);
            Assert.IsTrue(p.fortressAlive && e.fortressAlive);
        }
    }
}
