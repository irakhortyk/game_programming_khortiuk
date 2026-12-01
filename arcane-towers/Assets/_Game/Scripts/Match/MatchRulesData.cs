// ============================================================
// Клас: MatchRulesData
// Відповідальність: правила матчу (ScriptableObject): тривалість, момент подвоєння енергії, стартова/максимальна енергія і швидкості відновлення. Лише дані.
// Хто викликає / від чого залежить: EnergyBank (швидкості), GameManager і MatchRules (таймер; E2-T3); DefaultDataCreator створює «насіння» Data/MatchRules.asset.
// Ключові правила GDD: матч 4:00 (240 с); енергія max 10, старт 5, +1 за 2 с перші 3 хв (0,5/с), +1 за 1 с в останню хвилину (з 180-ї с).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Match
{
    [CreateAssetMenu(menuName = "Arcane Towers/Match Rules", fileName = "MatchRules")]
    public class MatchRulesData : ScriptableObject
    {
        [Header("Час матчу (с)")]
        public float matchDuration;        // 240
        public float doubleRateAt;         // 180 — з цієї секунди енергія йде вдвічі швидше

        [Header("Енергія")]
        public float energyStart;          // 5
        public float energyMax;            // 10
        public float energyRateNormal;     // 0,5 одиниці/с до doubleRateAt
        public float energyRateFast;       // 1,0 одиниці/с після
    }
}
