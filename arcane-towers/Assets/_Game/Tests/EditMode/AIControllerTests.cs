// ============================================================
// Клас: AIControllerTests
// Відповідальність: перевіряє AIController на TestArena з FakeBrain: думає раз на thinkInterval, виконує рішення через reactionDelay (не раніше), грає через
//   CardPlayService (енергія списується), wait нічого не грає, поза Playing не думає.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena, GameManager, FakeBrain, TestData.MakeProfile.
// Ключові правила GDD: §8 — ШІ періодично перевіряє карти; затримка реакції.
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class AIControllerTests
    {
        private TestArena _arena;
        private MatchRulesData _rules;
        private AIProfile _profile;
        private GameManager _gm;
        private AIController _ai;
        private FakeBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _rules = TestData.MakeRules(5f);
            _profile = TestData.MakeProfile();
            _profile.thinkInterval = 0.5f;
            _profile.reactionDelay = 1f;
            _gm = _arena.Root.AddComponent<GameManager>();
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 3);
            _brain = new FakeBrain(AIAction.Play(0, new Vector2(-5.5f, 8f), 1f, "test"));
            _ai = _arena.Root.AddComponent<AIController>();
            _ai.Init(_gm.Enemy, new CardPlayService(_arena.Context, _gm), _brain, _profile, _gm, _arena.Context, _arena.Loop);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
            Object.DestroyImmediate(_profile);
            _arena.Destroy();
        }

        [Test]
        public void ThinksOnInterval_ActsAfterReactionDelay()
        {
            _gm.StartMatch();
            int troop = -1;
            for (int i = 0; i < 4; i++)
            {
                if (_gm.Enemy.Deck.Hand[i].kind == ArcaneTowers.Cards.CardKind.Troop)
                {
                    troop = i;
                    break;
                }
            }
            _brain.Next = AIAction.Play(troop, new Vector2(-5.5f, 8f), 1f, "test");
            _arena.Loop.Step(0.5f);                          // думає (Elapsed 0,5), дія запланована на 1,5
            Assert.AreEqual(1, _ai.Decisions);
            Assert.IsTrue(_ai.HasPending);
            Assert.AreEqual(0, _ai.Plays);
            _arena.Loop.Step(0.5f);                          // 1,0 — ще чекає, нових рішень не приймає
            Assert.AreEqual(1, _ai.Decisions);
            Assert.AreEqual(0, _ai.Plays);
            _arena.Loop.Step(0.5f);                          // 1,5 — грає
            Assert.AreEqual(1, _ai.Plays);
            Assert.IsFalse(_ai.HasPending);
            Assert.Less(_gm.Enemy.Energy.Current, 5f, "енергію списано через CardPlayService (5 + 0,75 − 3)");
            Assert.AreEqual(7, UnitRegistry.All.Count, "юніт на полі");
        }

        [Test]
        public void Wait_PlaysNothing_NotPlaying_DoesNotThink()
        {
            _brain.Next = AIAction.Wait("test");
            _arena.Loop.Step(1f);                            // Ready — не думає
            Assert.AreEqual(0, _ai.Decisions);
            _gm.StartMatch();
            _arena.Loop.Step(1f);
            Assert.AreEqual(1, _ai.Decisions);
            Assert.AreEqual(0, _ai.Plays);
            Assert.AreEqual(6, UnitRegistry.All.Count);
        }
    }
}
