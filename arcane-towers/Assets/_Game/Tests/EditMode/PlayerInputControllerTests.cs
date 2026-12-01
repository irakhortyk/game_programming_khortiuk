// ============================================================
// Клас: PlayerInputControllerTests
// Відповідальність: перевіряє PlayerInputController без миші: SelectCard (зони видимі лише для Troop), TryPlayAt → Ok знімає вибір і ховає зони,
//   відмова кидає PlayRejected і лишає вибір; ClearSelection → SelectionChanged(−1); без вибору TryPlayAt кидає виняток.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena, GameManager, CardPlayService, DeployZoneHighlighter на порожніх GameObject-ах.
// Ключові правила GDD: §Р1 — ввід через Input System (Update тут не викликається, перевіряємо публічні методи).
// ============================================================
using System;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class PlayerInputControllerTests
    {
        private TestArena _arena;
        private MatchRulesData _rules;
        private GameManager _gm;
        private PlayerInputController _input;
        private DeployZoneHighlighter _zones;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _rules = TestData.MakeRules(5f);
            _gm = _arena.Root.AddComponent<GameManager>();
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 3);
            _gm.StartMatch();
            var zonesRoot = new GameObject("DeployZones");
            zonesRoot.transform.SetParent(_arena.Root.transform);
            var left = new GameObject("Zone_L");
            left.transform.SetParent(zonesRoot.transform);
            var right = new GameObject("Zone_R");
            right.transform.SetParent(zonesRoot.transform);
            _zones = zonesRoot.AddComponent<DeployZoneHighlighter>();
            _zones.Setup(new[] { left, right });
            _input = _arena.Root.AddComponent<PlayerInputController>();
            _input.Setup(null, _zones);
            _input.Init(new CardPlayService(_arena.Context, _gm), _gm.Player);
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
                if (_gm.Player.Deck.Hand[i].kind == kind)
                {
                    return i;
                }
            }
            Assert.Fail("у руці немає " + kind);
            return -1;
        }

        [Test]
        public void SelectTroop_ShowsZones_SelectSpell_HidesThem()
        {
            Assert.IsFalse(_zones.Visible);
            int changed = -2;
            _input.SelectionChanged += i => changed = i;
            int troop = Slot(CardKind.Troop);
            _input.SelectCard(troop);
            Assert.AreEqual(troop, _input.SelectedIndex);
            Assert.AreEqual(troop, changed);
            Assert.IsTrue(_zones.Visible);
            _input.SelectCard(Slot(CardKind.Spell));
            Assert.IsFalse(_zones.Visible);
        }

        [Test]
        public void TryPlayAt_Ok_ClearsSelection_HidesZones()
        {
            _input.SelectCard(Slot(CardKind.Troop));
            Assert.AreEqual(PlayResult.Ok, _input.TryPlayAt(new Vector2(-5.5f, -8f)));
            Assert.AreEqual(-1, _input.SelectedIndex);
            Assert.IsNull(_input.SelectedCard);
            Assert.IsFalse(_zones.Visible);
        }

        [Test]
        public void TryPlayAt_Rejected_RaisesPlayRejected_KeepsSelection()
        {
            PlayResult rejected = PlayResult.Ok;
            _input.PlayRejected += r => rejected = r;
            int troop = Slot(CardKind.Troop);
            _input.SelectCard(troop);
            Assert.AreEqual(PlayResult.InvalidZone, _input.TryPlayAt(new Vector2(0f, 8f)));
            Assert.AreEqual(PlayResult.InvalidZone, rejected);
            Assert.AreEqual(troop, _input.SelectedIndex);
            Assert.IsTrue(_zones.Visible);
        }

        [Test]
        public void ClearSelection_RaisesMinusOne_NoSelection_Throws()
        {
            int changed = 0;
            _input.SelectionChanged += i => changed = i;
            _input.SelectCard(0);
            _input.ClearSelection();
            Assert.AreEqual(-1, changed);
            Assert.Throws<InvalidOperationException>(() => _input.TryPlayAt(Vector2.zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => _input.SelectCard(4));
        }
    }
}
