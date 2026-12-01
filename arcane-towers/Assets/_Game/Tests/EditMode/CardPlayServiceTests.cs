// ============================================================
// Клас: CardPlayServiceTests
// Відповідальність: перевіряє CardPlayService на TestArena: військо поза зоною → InvalidZone без змін; у зоні → Ok, −cost, юніт на полі, колода крутиться;
//   заклинання на ворожій половині → Ok; поза ареною → InvalidZone; брак енергії → NotEnoughEnergy і колода стоїть; до StartMatch → MatchNotRunning; CardPlayed.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena (колода 3 Воїни по 3 + 3 кулі по 4), GameManager, TestData.MakeRules.
// Ключові правила GDD: §5 — без енергії карту не зіграти; §Р4 — зони своєї половини; заклинання будь-де в арені.
// ============================================================
using System;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class CardPlayServiceTests
    {
        private static readonly Vector2 InLeftZone = new Vector2(-5.5f, -8f);
        private TestArena _arena;
        private MatchRulesData _rules;
        private GameManager _gm;
        private CardPlayService _service;
        private PlayerSide _side;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _rules = TestData.MakeRules(5f);
            _gm = _arena.Root.AddComponent<GameManager>();
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 3);
            _gm.StartMatch();
            _service = new CardPlayService(_arena.Context, _gm);
            _side = _gm.Player;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_rules);
            _arena.Destroy();
        }

        private int Slot(CardKind kind)
        {
            for (int i = 0; i < Deck.HandSize; i++)
            {
                if (_side.Deck.Hand[i].kind == kind)
                {
                    return i;
                }
            }
            Assert.Fail("у руці немає карти типу " + kind);
            return -1;
        }

        [Test]
        public void Troop_OutsideZone_InvalidZone_NothingChanges()
        {
            int i = Slot(CardKind.Troop);
            CardData before = _side.Deck.Hand[i];
            Assert.AreEqual(PlayResult.InvalidZone, _service.TryPlay(_side, i, new Vector2(0f, -8f)));
            Assert.AreEqual(5f, _side.Energy.Current);
            Assert.AreSame(before, _side.Deck.Hand[i]);
            Assert.AreEqual(6, UnitRegistry.All.Count, "лише 6 споруд");
        }

        [Test]
        public void Troop_InZone_Ok_SpendsEnergy_SpawnsUnit_CyclesDeck()
        {
            int i = Slot(CardKind.Troop);
            CardData played = _side.Deck.Hand[i];
            Assert.AreEqual(PlayResult.Ok, _service.TryPlay(_side, i, InLeftZone));
            Assert.AreEqual(2f, _side.Energy.Current);
            Assert.AreNotSame(played, _side.Deck.Hand[i], "слот отримав нову карту");
            Assert.AreEqual(7, UnitRegistry.All.Count);
            ITargetable unit = UnitRegistry.All[6];
            Assert.AreEqual(Team.Player, unit.Team);
            Assert.AreEqual(TargetKind.Ground, unit.Kind);
            Assert.AreEqual(InLeftZone, unit.Position);
        }

        [Test]
        public void Spell_OnEnemyHalf_Ok()
        {
            int i = Slot(CardKind.Spell);
            Assert.AreEqual(PlayResult.Ok, _service.TryPlay(_side, i, new Vector2(0f, 8f)));
            Assert.AreEqual(1f, _side.Energy.Current);
            Assert.AreEqual(1, _arena.Context.Spells.PendingCount, "куля чекає 0,6 с");
        }

        [Test]
        public void Spell_OutsideArena_InvalidZone()
        {
            int i = Slot(CardKind.Spell);
            Assert.AreEqual(PlayResult.InvalidZone, _service.TryPlay(_side, i, new Vector2(0f, 20f)));
            Assert.AreEqual(5f, _side.Energy.Current);
        }

        [Test]
        public void NotEnoughEnergy_DeckUnchanged()
        {
            MatchRulesData poor = TestData.MakeRules(2f);
            _gm.Init(poor, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 3);
            _gm.StartMatch();
            _side = _gm.Player;
            int i = Slot(CardKind.Troop);
            CardData before = _side.Deck.Hand[i];
            Assert.AreEqual(PlayResult.NotEnoughEnergy, _service.TryPlay(_side, i, InLeftZone));
            Assert.AreEqual(2f, _side.Energy.Current);
            Assert.AreSame(before, _side.Deck.Hand[i]);
            UnityEngine.Object.DestroyImmediate(poor);
        }

        [Test]
        public void BeforeStart_MatchNotRunning()
        {
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 3);   // знову Ready
            _side = _gm.Player;
            Assert.AreEqual(PlayResult.MatchNotRunning, _service.TryPlay(_side, 0, InLeftZone));
            Assert.AreEqual(5f, _side.Energy.Current);
        }

        [Test]
        public void Ok_RaisesCardPlayed()
        {
            Team team = Team.Enemy;
            CardData card = null;
            GameEvents.CardPlayed += (t, c, p) => { team = t; card = c; };
            int i = Slot(CardKind.Spell);
            CardData expected = _side.Deck.Hand[i];
            _service.TryPlay(_side, i, Vector2.zero);
            Assert.AreEqual(Team.Player, team);
            Assert.AreSame(expected, card);
        }

        [Test]
        public void BadIndex_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _service.TryPlay(_side, 4, InLeftZone));
        }
    }
}
