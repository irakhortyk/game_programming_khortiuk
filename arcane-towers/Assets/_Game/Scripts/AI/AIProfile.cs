// ============================================================
// Клас: AIProfile
// Відповідальність: параметри ШІ (ScriptableObject): темп рішень, затримка реакції, шум і ваги евристик ScoreBrain. Рівень складності = інший набір цифр.
// Хто викликає / від чого залежить: ArenaInstaller.Start → AIController.Init(profile) і new ScoreBrain(profile); ScoreHeuristics читає ваги;
//   DefaultDataCreator створює Data/AI/*.asset. AIProfileTests (E3-T4). E6-B1 додав siegeBonus і minHealCount (ScoreBrain не грав Голема, спамив Лікування).
// Ключові правила GDD: §8 — базовий і покращений ШІ; рівні складності (додаткові бали).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.AI
{
    [CreateAssetMenu(menuName = "Arcane Towers/AI Profile", fileName = "NewAIProfile")]
    public class AIProfile : ScriptableObject
    {
        [Header("Темп")]
        public string displayName;
        public string tagline;                // E8-T5: підпис під кнопкою рівня в меню («повільний» тощо)
        public float thinkInterval;           // секунд між рішеннями
        public float reactionDelay;           // секунд від рішення до дії («бачить», але діє пізніше)
        [Range(0f, 1f)] public float randomNoise;   // ± частка шуму на score
        public int seed;                      // 0 — випадковий (годинник)
        public bool useScoreBrain;            // false — RandomBrain (базовий ШІ, рівень Easy)

        [Header("Ваги евристик (ScoreBrain)")]
        public float defenseWeight;           // оборона: × загроза дорозі
        public float attackWeakLaneWeight;    // атака: × слабкість ворожої башти
        public float saveForBigCardWeight;    // «почекати» на дорогу карту в спокої
        public float spellClusterWeight;      // Вогняна куля: × сумарна ціна кластера
        public int minClusterCountForSpell;   // мінімум юнітів у кластері для кулі
        public float minEnergyReserve;        // не атакувати, якщо після карти лишиться менше (оборона ігнорує)
        public float threatRadius;            // радіус оцінки загрози навколо своєї башти (тайлів)
        public int bigCardCost;               // «дорога карта» для накопичення (cost ≥)
        public float siegeBonus;              // атака: × (1 + siegeBonus) для карт, що б'ють лише споруди (Голем); 0 — без бонусу (E6-B1)
        public int minHealCount;              // Лікування лише якщо поранених у радіусі ≥ стільки (E6-B1); 0/1 — як раніше
    }
}
