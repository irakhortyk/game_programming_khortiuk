// ============================================================
// Клас: DeployRulesTests
// Відповідальність: перевіряє DeployRules: точка в лівій/правій зоні гравця → дорога; між дорогами або вище y = −2 → ні; для ворога зони дзеркальні;
//   IsInsideArena на межах 18×32.
// Хто викликає / від чого залежить: Unity Test Runner; TestData.MakeConfig (зони з §Р4).
// Ключові правила GDD: §Р4 — зони x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2].
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class DeployRulesTests
    {
        private ArenaConfig _cfg;

        [SetUp]
        public void SetUp() => _cfg = TestData.MakeConfig();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cfg);

        [TestCase(-5.5f, -8f, true, LaneId.Left)]
        [TestCase(5.5f, -8f, true, LaneId.Right)]
        [TestCase(-7.9f, -14.9f, true, LaneId.Left)]    // кут зони
        [TestCase(0f, -8f, false, LaneId.Left)]          // між дорогами
        [TestCase(-5.5f, -1f, false, LaneId.Left)]       // вище y = −2
        [TestCase(-5.5f, 8f, false, LaneId.Left)]        // ворожа половина
        public void Player_TryGetDeployLane(float x, float y, bool expected, LaneId expectedLane)
        {
            bool ok = DeployRules.TryGetDeployLane(_cfg, Team.Player, new Vector2(x, y), out LaneId lane);
            Assert.AreEqual(expected, ok);
            Assert.AreEqual(expectedLane, lane);
        }

        [Test]
        public void Enemy_ZonesMirrored()
        {
            Assert.IsTrue(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, new Vector2(-5.5f, 8f), out LaneId lane));
            Assert.AreEqual(LaneId.Left, lane);
            Assert.IsTrue(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, new Vector2(5.5f, 14f), out lane));
            Assert.AreEqual(LaneId.Right, lane);
            Assert.IsFalse(DeployRules.TryGetDeployLane(_cfg, Team.Enemy, new Vector2(-5.5f, -8f), out lane));
        }

        [Test]
        public void ZoneFor_EnemyIsMirrorOfPlayer()
        {
            Rect player = DeployRules.ZoneFor(_cfg, Team.Player, LaneId.Left);
            Rect enemy = DeployRules.ZoneFor(_cfg, Team.Enemy, LaneId.Left);
            Assert.AreEqual(player.xMin, enemy.xMin);
            Assert.AreEqual(-player.yMax, enemy.yMin);
            Assert.AreEqual(-player.yMin, enemy.yMax);
        }

        [TestCase(0f, 0f, true)]
        [TestCase(9f, 16f, true)]
        [TestCase(9.1f, 0f, false)]
        [TestCase(0f, -16.5f, false)]
        public void IsInsideArena(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, DeployRules.IsInsideArena(_cfg, new Vector2(x, y)));
        }
    }
}
