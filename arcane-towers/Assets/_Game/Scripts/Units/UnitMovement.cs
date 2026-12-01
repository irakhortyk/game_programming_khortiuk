// ============================================================
// Клас: UnitMovement
// Відповідальність: куди і як іде юніт: крок до точки без перестрибу, маршрут по waypoint-ах дороги, правило річки (наземні — через міст).
// Хто викликає / від чого залежить: Unit створює в Init і викликає GetLaneDestination + Step у Tick; UnitMovementTests. Звичайний клас, не компонент.
//   Залежить від LanePath (waypoint-и) і TeamUtil.ForwardY (напрям ходу).
// Ключові правила GDD: п.5 — своєю дорогою до ворожої башти, далі до фортеці; §Р4 — річка y ∈ [−1; 1], мости x = ±5,5.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class UnitMovement
    {
        private const float ReachDistance = 0.05f;   // ближче — waypoint вважається досягнутим

        private readonly LanePath _lane;
        private readonly Team _team;
        private readonly TargetKind _kind;
        private readonly Vector2 _bridge;
        private readonly float _riverMinY;
        private readonly float _riverMaxY;
        private int _nextWaypoint;
        private bool _waypointsDone;                 // останній waypoint пройдено — далі лише до цілі

        /// <summary>Індекс наступного waypoint-а (для тестів і налагодження).</summary>
        public int NextWaypoint => _nextWaypoint;

        public UnitMovement(LanePath lane, Team team, TargetKind kind, Vector2 bridge, float riverMinY, float riverMaxY, Vector2 startPos)
        {
            _lane = lane;
            _team = team;
            _kind = kind;
            _bridge = bridge;
            _riverMinY = riverMinY;
            _riverMaxY = riverMaxY;
            _nextWaypoint = lane.ClosestIndex(startPos);
            if (IsBeyond(startPos, lane.GetWaypoint(_nextWaypoint)))
            {
                _nextWaypoint = lane.NextIndex(team, _nextWaypoint);   // найближчий уже позаду — не вертатися
            }
        }

        /// <summary>Крок до target зі швидкістю speed (тайлів/с) за dt; не перестрибує ціль.</summary>
        public static Vector2 Step(Vector2 pos, Vector2 target, float speed, float dt)
        {
            return Vector2.MoveTowards(pos, target, speed * dt);
        }

        /// <summary>Правило річки: наземний юніт по інший бік річки від цілі (і не на самій річці) іде спершу на міст; Air — навпростець.</summary>
        public static Vector2 ViaBridge(Vector2 pos, Vector2 target, TargetKind kind, Vector2 bridge, float riverMinY, float riverMaxY)
        {
            if (kind == TargetKind.Air)
            {
                return target;
            }
            bool differentSides = Mathf.Sign(pos.y) != Mathf.Sign(target.y);
            bool onRiver = pos.y >= riverMinY && pos.y <= riverMaxY;
            return differentSides && !onRiver ? bridge : target;
        }

        /// <summary>Наступна точка руху: waypoint-и дороги по черзі, доки наступний не лежить далі за ціль по осі ходу; далі — сама ціль (через міст, якщо треба).</summary>
        public Vector2 GetLaneDestination(Vector2 pos, Vector2 objective)
        {
            while (!_waypointsDone)
            {
                Vector2 wp = _lane.GetWaypoint(_nextWaypoint);
                if (IsBeyond(wp, objective))
                {
                    break;                                         // waypoint за ціллю — йдемо прямо до цілі
                }
                if (Vector2.Distance(pos, wp) > ReachDistance)
                {
                    return wp;
                }
                int next = _lane.NextIndex(_team, _nextWaypoint);
                if (next == _nextWaypoint)
                {
                    _waypointsDone = true;                         // це був останній
                    break;
                }
                _nextWaypoint = next;
            }
            return GetChaseDestination(pos, objective);
        }

        /// <summary>Куди йти до довільної точки (переслідування цілі): прямо або, якщо наземний і річка між, спершу на міст.</summary>
        public Vector2 GetChaseDestination(Vector2 pos, Vector2 targetPos)
        {
            return ViaBridge(pos, targetPos, _kind, _bridge, _riverMinY, _riverMaxY);
        }

        // Чи point далі за reference по напряму ходу команди (гравець — угору, ворог — униз).
        private bool IsBeyond(Vector2 point, Vector2 reference)
        {
            return TeamUtil.ForwardY(_team) * (point.y - reference.y) > 0f;
        }
    }
}
