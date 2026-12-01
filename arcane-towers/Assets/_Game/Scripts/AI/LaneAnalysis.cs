// ============================================================
// Клас: LaneAnalysis
// Відповідальність: чисті оцінки доріг для атаки: слабша ворожа дорога (менше HP башти; знищена = 0 — найслабша) і частка HP ворожої башти.
// Хто викликає / від чого залежить: ScoreBrain (E3-T3); читає лише AIContext (EnemyTowerHp, EnemyTowerMaxHp). ThreatEvaluatorTests.
// Ключові правила GDD: §8 «атакує слабшу башту».
// ============================================================
using ArcaneTowers.Core;

namespace ArcaneTowers.AI
{
    public static class LaneAnalysis
    {
        /// <summary>Дорога з меншим HP ворожої башти; за рівності — ліва.</summary>
        public static LaneId WeakerEnemyLane(AIContext c)
        {
            return c.EnemyTowerHp[(int)LaneId.Right] < c.EnemyTowerHp[(int)LaneId.Left] ? LaneId.Right : LaneId.Left;
        }

        /// <summary>HP ворожої башти / максимум (0 — знищена).</summary>
        public static float EnemyTowerHpFraction(AIContext c, LaneId lane)
        {
            float max = c.EnemyTowerMaxHp[(int)lane];
            return max > 0f ? c.EnemyTowerHp[(int)lane] / max : 0f;
        }
    }
}
