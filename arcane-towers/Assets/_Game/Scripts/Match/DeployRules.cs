// ============================================================
// Клас: DeployRules
// Відповідальність: чисті правила розміщення: чи точка в арені; у якій зоні розміщення своєї половини вона лежить (дорога зони = дорога юніта).
//   Для ворога зони дзеркальні по y. Ті самі правила використовують гравець (CardPlayService) і ШІ.
// Хто викликає / від чого залежить: CardPlayService.TryPlay; AIController (E3); DeployZoneHighlighter малює ті самі Rect. DeployRulesTests.
// Ключові правила GDD: §Р4 — зони гравця x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2]; заклинання — будь-де в межах арени 18×32.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Match
{
    public static class DeployRules
    {
        /// <summary>Точка в межах арени (|x| ≤ width/2, |y| ≤ height/2).</summary>
        public static bool IsInsideArena(ArenaConfig cfg, Vector2 point)
        {
            return Mathf.Abs(point.x) <= cfg.HalfWidth && Mathf.Abs(point.y) <= cfg.HalfHeight;
        }

        /// <summary>true і дорога зони, якщо точка в одній із двох зон розміщення команди team; інакше false (lane = Left).</summary>
        public static bool TryGetDeployLane(ArenaConfig cfg, Team team, Vector2 point, out LaneId lane)
        {
            if (ZoneFor(cfg, team, LaneId.Left).Contains(point))
            {
                lane = LaneId.Left;
                return true;
            }
            if (ZoneFor(cfg, team, LaneId.Right).Contains(point))
            {
                lane = LaneId.Right;
                return true;
            }
            lane = LaneId.Left;
            return false;
        }

        /// <summary>Прямокутник зони команди на дорозі lane (ворог — дзеркало зони гравця).</summary>
        public static Rect ZoneFor(ArenaConfig cfg, Team team, LaneId lane)
        {
            Rect zone = lane == LaneId.Left ? cfg.playerLeftDeployZone : cfg.playerRightDeployZone;
            return team == Team.Player ? zone : ArenaConfig.Mirror(zone);
        }
    }
}
