// ============================================================
// Клас: ThreatEvaluator
// Відповідальність: чисті оцінки загрози для ШІ: LaneThreat — сума «ваги» ворожих юнітів біля точки захисту дороги (башта або фортеця), NeedsAntiAir — чи є
//   серед них Air. Формули прості, усі коефіцієнти — параметри (їх передає AIProfile).
// Хто викликає / від чого залежить: ScoreBrain (E3-T3); читає лише AIContext (Enemies, OwnDefencePoint). ThreatEvaluatorTests.
// Ключові правила GDD: §8 «захищається, якщо вороги наблизилися до башти».
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public static class ThreatEvaluator
    {
        /// <summary>Σ по ворожих юнітах у межах radius від точки захисту дороги: cost × hpFraction × (1 + (radius − dist) / radius). Ближче і дорожче — більше.</summary>
        public static float LaneThreat(AIContext c, LaneId lane, float radius)
        {
            Vector2 defence = c.OwnDefencePoint(lane);
            float sum = 0f;
            foreach (UnitSnapshot u in c.Enemies)
            {
                float dist = Vector2.Distance(u.position, defence);
                if (dist > radius)
                {
                    continue;
                }
                sum += u.cost * u.HpFraction * (1f + (radius - dist) / radius);
            }
            return sum;
        }

        /// <summary>Чи є серед загрози в radius хоч один Air-юніт (тоді Воїн/Голем марні — потрібен Лучник/Дрон).</summary>
        public static bool NeedsAntiAir(AIContext c, LaneId lane, float radius)
        {
            Vector2 defence = c.OwnDefencePoint(lane);
            foreach (UnitSnapshot u in c.Enemies)
            {
                if (u.kind == TargetKind.Air && Vector2.Distance(u.position, defence) <= radius)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
