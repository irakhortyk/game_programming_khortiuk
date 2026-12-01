// ============================================================
// Клас: RandomBrainTests
// Відповідальність: перевіряє RandomBrain на вручну зібраному AIContext: не бере карту дорожчу за енергію; при 0 енергії → wait; точка війська завжди в зоні
//   ворога (DeployRules); шкода летить у найближчого ворога до своєї башти, без ворогів → wait; лікування — у найбільш пораненого свого.
// Хто викликає / від чого залежить: Unity Test Runner; TestData (конфіг, карти), DeployRules.
// Ключові правила GDD: §8 «Базовий ШІ»; §Р4 — зони ворога дзеркальні (y ∈ [2; 15]).
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class RandomBrainTests
    {
        private readonly List<Object> _created = new List<Object>();
        private ArenaConfig _cfg;
        private UnitData _warrior;
        private SpellData _fireball;
        private SpellData _heal;

        [SetUp]
        public void SetUp()
        {
            _cfg = Keep(TestData.MakeConfig());
            _warrior = Keep(TestData.MakeWarriorData());
            _fireball = Keep(TestData.MakeFireball());
            _heal = Keep(ScriptableObject.CreateInstance<SpellData>());
            _heal.effect = SpellEffect.Heal;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created)
            {
                Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        private T Keep<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private CardData Troop(string id, int cost) => Keep(TestData.MakeCard(id, cost, _warrior, null));
        private CardData Spell(string id, int cost, SpellData spell) => Keep(TestData.MakeCard(id, cost, null, spell));

        private AIContext Context(float energy, params CardData[] hand)
        {
            return new AIContext { Team = Team.Enemy, Energy = energy, Hand = hand, Config = _cfg };
        }

        private static UnitSnapshot Unit(float x, float y, float hp = 900f, float max = 900f)
        {
            return new UnitSnapshot { position = new Vector2(x, y), kind = TargetKind.Ground, hp = hp, maxHp = max, cost = 3 };
        }

        [Test]
        public void NeverPicksCardCostlierThanEnergy()
        {
            var brain = new RandomBrain(new System.Random(1));
            AIContext c = Context(3f, Troop("a", 3), Troop("b", 4), Troop("c", 5), Troop("d", 3));
            for (int i = 0; i < 50; i++)
            {
                AIAction a = brain.Decide(c);
                Assert.IsFalse(a.wait);
                Assert.IsTrue(a.handIndex == 0 || a.handIndex == 3, "вибрано слот " + a.handIndex);
            }
        }

        [Test]
        public void ZeroEnergy_Waits()
        {
            var brain = new RandomBrain(new System.Random(2));
            AIAction a = brain.Decide(Context(0f, Troop("a", 3), Troop("b", 3), Troop("c", 3), Troop("d", 3)));
            Assert.IsTrue(a.wait);
        }

        [Test]
        public void TroopPoint_AlwaysInsideEnemyZone()
        {
            var brain = new RandomBrain(new System.Random(3));
            AIContext c = Context(10f, Troop("a", 3), Troop("b", 3), Troop("c", 3), Troop("d", 3));
            for (int i = 0; i < 50; i++)
            {
                AIAction a = brain.Decide(c);
                Assert.IsTrue(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, a.point, out LaneId _), "точка поза зоною: " + a.point);
            }
        }

        [Test]
        public void Damage_TargetsNearestEnemyToOwnTower_NoEnemies_Waits()
        {
            var brain = new RandomBrain(new System.Random(4));
            AIContext c = Context(10f, Spell("fb", 4, _fireball), Spell("fb2", 4, _fireball), Spell("fb3", 4, _fireball), Spell("fb4", 4, _fireball));
            c.OwnTowerHp = new[] { 1500f, 1500f };
            c.OwnTowerPos = new[] { new Vector2(-5.5f, 9.5f), new Vector2(5.5f, 9.5f) };
            Assert.IsTrue(brain.Decide(c).wait, "без ворогів — чекати");
            c.Enemies.Add(Unit(-5.5f, 5f));                        // близько до лівої башти
            c.Enemies.Add(Unit(5.5f, -8f));                        // далеко від обох
            for (int i = 0; i < 10; i++)
            {
                AIAction a = brain.Decide(c);
                Assert.IsFalse(a.wait);
                Assert.AreEqual(new Vector2(-5.5f, 5f), a.point);
            }
        }

        [Test]
        public void Heal_TargetsMostHurtOwnUnit_NoneHurt_Waits()
        {
            var brain = new RandomBrain(new System.Random(5));
            AIContext c = Context(10f, Spell("h", 3, _heal), Spell("h2", 3, _heal), Spell("h3", 3, _heal), Spell("h4", 3, _heal));
            c.Own.Add(Unit(0f, 8f));
            Assert.IsTrue(brain.Decide(c).wait, "усі цілі — чекати");
            c.Own.Add(Unit(1f, 7f, 300f));
            c.Own.Add(Unit(2f, 6f, 600f));
            AIAction a = brain.Decide(c);
            Assert.IsFalse(a.wait);
            Assert.AreEqual(new Vector2(1f, 7f), a.point);
        }
    }
}
