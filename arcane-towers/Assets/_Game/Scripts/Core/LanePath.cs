// ============================================================
// Клас: LanePath
// Відповідальність: маршрут однієї дороги — упорядкований список waypoint-ів від низу (бік гравця) до верху (бік ворога).
// Хто викликає / від чого залежить: ArenaBootstrapper створює й заповнює через Setup; UnitMovement питає NextIndex/GetWaypoint/ClosestIndex.
//   Без Update: лише читання позицій дочірніх Transform-ів.
// Ключові правила GDD: §Р4 — дорога x = ±5,5; гравець іде вгору (+y), ворог — униз (−y).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Core
{
    public class LanePath : MonoBehaviour
    {
        [SerializeField] private LaneId _laneId;
        [SerializeField] private Transform[] _waypoints;   // WP_0 (y = −12) … WP_4 (y = +12)

        /// <summary>Яка це дорога: ліва чи права.</summary>
        public LaneId LaneId => _laneId;

        /// <summary>Кількість точок маршруту.</summary>
        public int Count => _waypoints.Length;

        /// <summary>Задає дорогу й точки. Викликає ArenaBootstrapper під час генерації сцени.</summary>
        public void Setup(LaneId laneId, Transform[] waypoints)
        {
            _laneId = laneId;
            _waypoints = waypoints;
        }

        /// <summary>Світова позиція точки з індексом index.</summary>
        public Vector2 GetWaypoint(int index)
        {
            return _waypoints[index].position;
        }

        /// <summary>Наступний індекс по ходу команди: гравець — угору (+1), ворог — униз (−1). На краю маршруту індекс не змінюється.</summary>
        public int NextIndex(Team team, int current)
        {
            int step = (int)TeamUtil.ForwardY(team);   // +1 гравець, −1 ворог
            return Mathf.Clamp(current + step, 0, Count - 1);
        }

        /// <summary>Індекс найближчої до position точки (порівнюємо квадрати відстаней — без кореня).</summary>
        public int ClosestIndex(Vector2 position)
        {
            int best = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _waypoints.Length; i++)
            {
                float sqr = ((Vector2)_waypoints[i].position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }
    }
}
