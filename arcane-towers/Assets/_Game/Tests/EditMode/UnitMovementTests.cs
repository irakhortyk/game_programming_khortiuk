// ============================================================
// Клас: UnitMovementTests
// Відповідальність: перевіряє UnitMovement: крок без перестрибу, правило річки (Ground через міст, Air навпростець), маршрут по waypoint-ах
//   до башти (без зайвого WP_4), після смерті башти — до фортеці, старт за найближчим waypoint-ом, хід ворога вниз.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); одна дорога з TestArena.CreateLane; без башт і реєстру.
// Ключові правила GDD: п.5 — дорогою до башти, далі до фортеці; §Р4 — річка y ∈ [−1; 1], міст x = −5,5.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class UnitMovementTests
    {
        private const float LaneX = -5.5f;
        private const float RiverMin = -1f;
        private const float RiverMax = 1f;
        private static readonly Vector2 Bridge = new Vector2(LaneX, 0f);
        private static readonly Vector2 EnemyTower = new Vector2(LaneX, 9.5f);
        private static readonly Vector2 EnemyFortress = new Vector2(0f, 13f);
        private static readonly Vector2 PlayerTower = new Vector2(LaneX, -9.5f);

        private GameObject _root;
        private LanePath _lane;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("LaneRoot");
            _lane = TestArena.CreateLane(LaneId.Left, LaneX, _root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        private UnitMovement Ground(Vector2 start, Team team = Team.Player)
        {
            return new UnitMovement(_lane, team, TargetKind.Ground, Bridge, RiverMin, RiverMax, start);
        }

        private Vector2 Wp(int i)
        {
            return _lane.GetWaypoint(i);
        }

        [Test]
        public void Step_DoesNotOvershoot()
        {
            Assert.AreEqual(new Vector2(0f, 1f), UnitMovement.Step(Vector2.zero, new Vector2(0f, 1f), 10f, 1f));
        }

        [Test]
        public void Step_MovesSpeedTimesDt()
        {
            Assert.AreEqual(new Vector2(0f, 1f), UnitMovement.Step(Vector2.zero, new Vector2(0f, 10f), 2f, 0.5f));
        }

        [Test]
        public void ViaBridge_GroundAcrossRiver_GoesToBridge()
        {
            Assert.AreEqual(Bridge, UnitMovement.ViaBridge(new Vector2(-3f, -5f), new Vector2(-3f, 5f), TargetKind.Ground, Bridge, RiverMin, RiverMax));
        }

        [Test]
        public void ViaBridge_Air_GoesStraight()
        {
            Vector2 target = new Vector2(-3f, 5f);
            Assert.AreEqual(target, UnitMovement.ViaBridge(new Vector2(-3f, -5f), target, TargetKind.Air, Bridge, RiverMin, RiverMax));
        }

        [Test]
        public void ViaBridge_OnRiverOrSameSide_GoesStraight()
        {
            Vector2 target = new Vector2(-3f, 5f);
            Assert.AreEqual(target, UnitMovement.ViaBridge(new Vector2(LaneX, 0.5f), target, TargetKind.Ground, Bridge, RiverMin, RiverMax));
            Vector2 sameSide = new Vector2(-3f, -2f);
            Assert.AreEqual(sameSide, UnitMovement.ViaBridge(new Vector2(-3f, -5f), sameSide, TargetKind.Ground, Bridge, RiverMin, RiverMax));
        }

        [Test]
        public void LaneDestination_FollowsWaypoints_ThenTowerInsteadOfLastWaypoint()
        {
            UnitMovement m = Ground(new Vector2(LaneX, -14f));

            Assert.AreEqual(Wp(0), m.GetLaneDestination(new Vector2(LaneX, -14f), EnemyTower));
            Assert.AreEqual(Wp(1), m.GetLaneDestination(Wp(0), EnemyTower));
            Assert.AreEqual(Wp(2), m.GetLaneDestination(Wp(1), EnemyTower));
            Assert.AreEqual(Wp(3), m.GetLaneDestination(Wp(2), EnemyTower));
            Assert.AreEqual(EnemyTower, m.GetLaneDestination(Wp(3), EnemyTower));          // WP_4 (y=12) за баштою (9,5) — пропускаємо
            Assert.AreEqual(EnemyTower, m.GetLaneDestination(new Vector2(LaneX, 8.5f), EnemyTower));
        }

        [Test]
        public void LaneDestination_AfterTowerDies_LastWaypointThenFortress()
        {
            UnitMovement m = Ground(Wp(3));

            Assert.AreEqual(Wp(4), m.GetLaneDestination(Wp(3), EnemyFortress));           // фортеця (13) далі за WP_4 (12)
            Assert.AreEqual(EnemyFortress, m.GetLaneDestination(Wp(4), EnemyFortress));
            Assert.AreEqual(EnemyFortress, m.GetLaneDestination(new Vector2(-3f, 12.5f), EnemyFortress));   // не вертається до WP_4
        }

        [Test]
        public void LaneDestination_StartBeyondClosestWaypoint_SkipsIt()
        {
            Vector2 start = new Vector2(LaneX, -11.9f);   // найближчий WP_0 (−12) уже позаду
            UnitMovement m = Ground(start);

            Assert.AreEqual(Wp(1), m.GetLaneDestination(start, EnemyTower));
        }

        [Test]
        public void LaneDestination_EnemyGoesDownTheLane()
        {
            Vector2 start = new Vector2(LaneX, 14f);
            UnitMovement m = Ground(start, Team.Enemy);

            Assert.AreEqual(Wp(4), m.GetLaneDestination(start, PlayerTower));
            Assert.AreEqual(Wp(3), m.GetLaneDestination(Wp(4), PlayerTower));
            Assert.AreEqual(Wp(2), m.GetLaneDestination(Wp(3), PlayerTower));
            Assert.AreEqual(Wp(1), m.GetLaneDestination(Wp(2), PlayerTower));
            Assert.AreEqual(PlayerTower, m.GetLaneDestination(Wp(1), PlayerTower));        // WP_0 (−12) за баштою (−9,5)
        }
    }
}
