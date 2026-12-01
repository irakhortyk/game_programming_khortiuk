// ============================================================
// Клас: ScoreBrainTests
// Відповідальність: сценарії ScoreBrain на штучних AIContext (шум 0): Голем біля лівої башти + Воїн → оборона Left; Дрон біля башти + Воїн і Лучник → Лучник;
//   3 вороги купою біля мосту + Вогняна куля → куля в центр; спокій, енергія 3, Голем у руці → Wait; спокій, енергія 9 → атака по слабшій дорозі;
//   резерв енергії блокує атаку, але не оборону. E6-B1: спокій, енергія 5, Голем у руці → грає Голема (SiegeFactor); один поранений → не лікує, двоє → лікує.
// Хто викликає / від чого залежить: Unity Test Runner; TestData (конфіг, профіль, карти), DeployRules.
// Ключові правила GDD: §8 «Покращений ШІ»: захист, слабша башта, накопичення, заклинання проти груп, score.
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
    public class ScoreBrainTests
    {
        private static readonly Vector2 LeftTower = new Vector2(-5.5f, 9.5f);
        private static readonly Vector2 RightTower = new Vector2(5.5f, 9.5f);
        private readonly List<Object> _created = new List<Object>();
        private ArenaConfig _cfg;
        private AIProfile _profile;
        private UnitData _warrior;
        private UnitData _archer;
        private UnitData _golem;
        private SpellData _fireball;
        private SpellData _heal;

        [SetUp]
        public void SetUp()
        {
            _cfg = Keep(TestData.MakeConfig());
            _profile = Keep(TestData.MakeProfile());
            _warrior = Keep(TestData.MakeWarriorData());
            _archer = Keep(TestData.MakeArcherData());
            _golem = Keep(TestData.MakeWarriorData());
            _golem.targets = TargetMask.Building;
            _fireball = Keep(TestData.MakeFireball());
            _heal = Keep(TestData.MakeHeal());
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

        private CardData Card(string id, int cost, UnitData unit, SpellData spell = null) => Keep(TestData.MakeCard(id, cost, unit, spell));

        private AIContext Context(float energy, params CardData[] hand)
        {
            return new AIContext
            {
                Team = Team.Enemy,
                Energy = energy,
                Hand = hand,
                Config = _cfg,
                OwnTowerHp = new[] { 1500f, 1500f },
                OwnTowerMaxHp = new[] { 1500f, 1500f },
                OwnTowerPos = new[] { LeftTower, RightTower },
                OwnFortressHp = 3000f,
                OwnFortressPos = new Vector2(0f, 13f),
                EnemyTowerHp = new[] { 1500f, 1500f },
                EnemyTowerMaxHp = new[] { 1500f, 1500f }
            };
        }

        private static UnitSnapshot Enemy(Vector2 pos, int cost, TargetKind kind = TargetKind.Ground)
        {
            return new UnitSnapshot { position = pos, kind = kind, hp = 100f, maxHp = 100f, cost = cost };
        }

        private ScoreBrain Brain() => new ScoreBrain(_profile, new System.Random(1));

        [Test]
        public void GolemNearLeftTower_WarriorInHand_DefendsLeft()
        {
            AIContext c = Context(3f, Card("warrior", 3, _warrior), Card("fireball", 4, null, _fireball), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -2f), 5));
            AIAction a = Brain().Decide(c);
            Assert.IsFalse(a.wait);
            Assert.AreEqual(0, a.handIndex);
            StringAssert.Contains("оборона Left", a.reason);
            Assert.IsTrue(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, a.point, out LaneId lane));
            Assert.AreEqual(LaneId.Left, lane);
            Assert.Less(a.point.y, LeftTower.y, "між баштою і загрозою");
        }

        [Test]
        public void DroneNearTower_WarriorAndArcher_PicksArcher()
        {
            AIContext c = Context(4f, Card("warrior", 3, _warrior), Card("archer", 3, _archer), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            c.Enemies.Add(Enemy(RightTower + new Vector2(0f, -3f), 4, TargetKind.Air));
            AIAction a = Brain().Decide(c);
            Assert.AreEqual(1, a.handIndex, a.reason);
            StringAssert.Contains("оборона Right", a.reason);
        }

        [Test]
        public void ThreeEnemiesClusteredNearBridge_FireballInHand_CastsAtCenter()
        {
            AIContext c = Context(10f, Card("warrior", 3, _warrior), Card("fireball", 4, null, _fireball), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            c.Enemies.Add(Enemy(new Vector2(-5.5f, 0.5f), 3));       // далі 8 від башти — загрози нема, але купа є
            c.Enemies.Add(Enemy(new Vector2(-5f, 1f), 3));
            c.Enemies.Add(Enemy(new Vector2(-6f, 1f), 4));
            AIAction a = Brain().Decide(c);
            Assert.AreEqual(1, a.handIndex, a.reason);
            Assert.LessOrEqual(Vector2.Distance(a.point, new Vector2(-5.5f, 0.8f)), 1f);
            StringAssert.Contains("кластер з 3", a.reason);
        }

        [Test]
        public void Calm_Energy3_GolemInHand_Waits()
        {
            AIContext c = Context(3f, Card("warrior", 3, _warrior), Card("golem", 5, _golem), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            AIAction a = Brain().Decide(c);
            Assert.IsTrue(a.wait, a.reason);
        }

        [Test]
        public void Calm_Energy9_AttacksWeakerLane()
        {
            AIContext c = Context(9f, Card("warrior", 3, _warrior), Card("golem", 5, _golem), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            c.EnemyTowerHp[1] = 600f;
            AIAction a = Brain().Decide(c);
            Assert.IsFalse(a.wait, a.reason);
            StringAssert.Contains("атака Right", a.reason);
            Assert.IsTrue(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, a.point, out LaneId lane));
            Assert.AreEqual(LaneId.Right, lane);
            Assert.AreEqual(2.5f, a.point.y, 1e-4f, "біля мосту на своєму боці");
        }

        [Test]
        public void Calm_Energy5_GolemInHand_PlaysGolem()
        {
            AIContext c = Context(5f, Card("warrior", 3, _warrior), Card("golem", 5, _golem), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            AIAction a = Brain().Decide(c);
            Assert.IsFalse(a.wait, a.reason);
            Assert.AreEqual(1, a.handIndex, a.reason);
            StringAssert.Contains("атака", a.reason);
        }

        [Test]
        public void Reserve1_Energy5_GolemInHand_SavesUntil6()
        {
            _profile.minEnergyReserve = 1f;
            AIContext c = Context(5f, Card("warrior", 3, _warrior), Card("golem", 5, _golem), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            Assert.IsTrue(Brain().Decide(c).wait, "5 − 5 < резерв 1 → чекає на 6, а не грає Воїна");
            c.Energy = 6f;
            AIAction a = Brain().Decide(c);
            Assert.AreEqual(1, a.handIndex, a.reason);
        }

        [Test]
        public void Calm_Energy5_GolemInHand_NoSiegeBonus_PlaysCheaper()
        {
            _profile.siegeBonus = 0f;
            AIContext c = Context(5f, Card("warrior", 3, _warrior), Card("golem", 5, _golem), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            AIAction a = Brain().Decide(c);
            Assert.AreNotEqual(1, a.handIndex, "без бонусу штраф за ціну завжди топить Голема (поведінка до E6-B1)");
        }

        [Test]
        public void OneHurtUnit_HealInHand_DoesNotHeal_TwoHurt_Heals()
        {
            AIContext c = Context(10f, Card("warrior", 3, _warrior), Card("heal", 3, null, _heal), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            c.Own.Add(new UnitSnapshot { position = new Vector2(-5.5f, 4f), kind = TargetKind.Ground, hp = 30f, maxHp = 100f, cost = 3 });
            AIAction a = Brain().Decide(c);
            Assert.AreNotEqual(1, a.handIndex, "один поранений → не лікуємо: " + a.reason);
            c.Own.Add(new UnitSnapshot { position = new Vector2(-5f, 4.5f), kind = TargetKind.Ground, hp = 40f, maxHp = 100f, cost = 3 });
            a = Brain().Decide(c);
            Assert.AreEqual(1, a.handIndex, a.reason);
            StringAssert.Contains("2 поранених", a.reason);
        }

        [Test]
        public void EnergyReserve_BlocksAttack_NotDefense()
        {
            _profile.minEnergyReserve = 2f;
            AIContext c = Context(4f, Card("warrior", 3, _warrior), Card("w1", 3, _warrior), Card("w2", 3, _warrior), Card("w3", 3, _warrior));
            Assert.IsTrue(Brain().Decide(c).wait, "4 − 3 < 2 → не атакує");
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -2f), 5));
            AIAction a = Brain().Decide(c);
            Assert.IsFalse(a.wait);
            StringAssert.Contains("оборона", a.reason);
        }
    }
}
