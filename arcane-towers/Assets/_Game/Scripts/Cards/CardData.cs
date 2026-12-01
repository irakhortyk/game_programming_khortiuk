// ============================================================
// Клас: CardData
// Відповідальність: параметри однієї карти (ScriptableObject): вартість, тип і посилання на дані війська або заклинання. Жодної логіки.
// Хто викликає / від чого залежить: DeckData містить список; Deck тасує й видає; CardPlayService читає cost/kind/unit/spell; HUD — displayName/icon.
//   Нова карта = новий .asset + рядок у DeckData, без правки C#.
// Ключові правила GDD: §5 — карта коштує cost енергії; військо спавниться spawnCount юнітами з розкидом spawnSpread; заклинання — у точці кліку.
// ============================================================
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Cards
{
    [CreateAssetMenu(menuName = "Arcane Towers/Card Data", fileName = "NewCardData")]
    public class CardData : ScriptableObject
    {
        [Header("Опис")]
        public string cardId;                  // стабільний ідентифікатор для логів і тестів (напр. "warrior")
        public string displayName;
        public int cost;                       // енергії
        public Sprite icon;                    // може бути null до етапу графіки
        public Sprite iconDisabled;            // E8-T7: сіра версія іконки, поки бракує енергії (CardIconBuilder); null → icon з сірим tint
        public CardKind kind;

        [Header("Військо (kind = Troop)")]
        public UnitData unit;
        public int spawnCount;                 // скільки юнітів за одну карту
        public float spawnSpread;              // тайлів розкиду навколо точки розміщення

        [Header("Заклинання (kind = Spell)")]
        public SpellData spell;
    }
}
