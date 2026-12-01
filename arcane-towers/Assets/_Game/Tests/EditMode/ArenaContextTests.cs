// ============================================================
// Клас: ArenaContextTests
// Відповідальність: перевіряє ArenaContext: ціль дороги — жива ворожа башта, після її смерті — ворожа фортеця; міст і дорога за LaneId.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); TestArena (6 башт із Init).
// Ключові правила GDD: п.5 — після знищення башти юніт іде до фортеці.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class ArenaContextTests
    {
        private TestArena _arena;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
        }

        [TearDown]
        public void TearDown()
        {
            _arena.Destroy();
        }

        [Test]
        public void GetLaneObjective_AliveTower_ReturnsEnemyTowerOfLane()
        {
            Assert.AreSame(_arena.EnemyTowers[0], _arena.Context.GetLaneObjective(Team.Player, LaneId.Left));
            Assert.AreSame(_arena.EnemyTowers[1], _arena.Context.GetLaneObjective(Team.Player, LaneId.Right));
            Assert.AreSame(_arena.PlayerTowers[1], _arena.Context.GetLaneObjective(Team.Enemy, LaneId.Right));
        }

        [Test]
        public void GetLaneObjective_DeadTower_ReturnsEnemyFortress()
        {
            _arena.EnemyTowers[0].TakeDamage(_arena.TowerData.maxHp);

            Assert.AreSame(_arena.EnemyFortress, _arena.Context.GetLaneObjective(Team.Player, LaneId.Left));
            Assert.AreSame(_arena.EnemyTowers[1], _arena.Context.GetLaneObjective(Team.Player, LaneId.Right));   // інша дорога — без змін
        }

        [Test]
        public void GetBridge_And_GetLane()
        {
            Assert.AreEqual(new Vector2(-TestArena.LaneX, 0f), _arena.Context.GetBridge(LaneId.Left));
            Assert.AreEqual(new Vector2(TestArena.LaneX, 0f), _arena.Context.GetBridge(LaneId.Right));
            Assert.AreEqual(LaneId.Right, _arena.Context.GetLane(LaneId.Right).LaneId);
            Assert.AreSame(_arena.EnemyFortress, _arena.Context.GetFortress(Team.Enemy));
        }
    }
}
