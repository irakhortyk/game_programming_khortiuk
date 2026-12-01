// ============================================================
// Клас: LanePathTests
// Відповідальність: перевіряє LanePath: NextIndex для гравця (угору) і ворога (униз) із clamp на краях, ClosestIndex, GetWaypoint/Count.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); тимчасовий GameObject із 5 дочірніми точками, DestroyImmediate у TearDown.
// Ключові правила GDD: §Р4 — гравець іде вгору (+y), ворог — униз (−y).
// ============================================================
using ArcaneTowers.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class LanePathTests
    {
        private const float LaneX = -5.5f;
        private static readonly float[] WaypointY = { -12f, -7f, 0f, 7f, 12f };

        private GameObject _go;
        private LanePath _lane;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Lane_Test");
            var points = new Transform[WaypointY.Length];
            for (int i = 0; i < WaypointY.Length; i++)
            {
                var wp = new GameObject("WP_" + i).transform;
                wp.SetParent(_go.transform);
                wp.position = new Vector3(LaneX, WaypointY[i], 0f);
                points[i] = wp;
            }
            _lane = _go.AddComponent<LanePath>();
            _lane.Setup(LaneId.Left, points);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Setup_ExposesCountAndWaypoints()
        {
            Assert.AreEqual(LaneId.Left, _lane.LaneId);
            Assert.AreEqual(5, _lane.Count);
            Assert.AreEqual(new Vector2(LaneX, 0f), _lane.GetWaypoint(2));
        }

        [Test]
        public void NextIndex_PlayerGoesUp_ClampsAtLast()
        {
            Assert.AreEqual(1, _lane.NextIndex(Team.Player, 0));
            Assert.AreEqual(4, _lane.NextIndex(Team.Player, 3));
            Assert.AreEqual(4, _lane.NextIndex(Team.Player, 4));
        }

        [Test]
        public void NextIndex_EnemyGoesDown_ClampsAtFirst()
        {
            Assert.AreEqual(3, _lane.NextIndex(Team.Enemy, 4));
            Assert.AreEqual(0, _lane.NextIndex(Team.Enemy, 1));
            Assert.AreEqual(0, _lane.NextIndex(Team.Enemy, 0));
        }

        [Test]
        public void ClosestIndex_PicksNearestPoint()
        {
            Assert.AreEqual(1, _lane.ClosestIndex(new Vector2(-5f, -6.5f)));
            Assert.AreEqual(4, _lane.ClosestIndex(new Vector2(0f, 20f)));
            Assert.AreEqual(0, _lane.ClosestIndex(new Vector2(LaneX, -16f)));
        }
    }
}
