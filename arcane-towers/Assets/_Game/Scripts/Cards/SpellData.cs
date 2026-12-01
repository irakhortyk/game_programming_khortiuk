// ============================================================
// Клас: SpellData
// Відповідальність: параметри одного заклинання (ScriptableObject). Жодної логіки — лише дані.
// Хто викликає / від чого залежить: CardData.spell посилається; SpellCaster (E2-T5) читає; DefaultDataCreator створює «насіння».
// Ключові правила GDD: §5 — заклинання діє в радіусі в точці кліку після затримки; шкода спорудам множиться на buildingDamageMultiplier.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Cards
{
    [CreateAssetMenu(menuName = "Arcane Towers/Spell Data", fileName = "NewSpellData")]
    public class SpellData : ScriptableObject
    {
        [Header("Дія")]
        public SpellEffect effect;             // Damage або Heal
        public float radius;                   // тайлів від точки кліку
        public float delay;                    // секунд від кліку до спрацювання

        [Header("Сила")]
        public float damage;                   // лише для Damage
        public float buildingDamageMultiplier; // частка шкоди спорудам (напр. 0,35), лише для Damage
        public float heal;                     // лише для Heal
    }
}
