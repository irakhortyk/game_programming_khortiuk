// ============================================================
// Клас: DeckData
// Відповідальність: список карт однієї колоди (ScriptableObject). Рівно Deck.DeckSize (6) карт; OnValidate попереджає, якщо інакше.
// Хто викликає / від чого залежить: PlayerSide і AIController створюють Deck з cards; DefaultDataCreator / користувач заповнюють в Inspector.
// Ключові правила GDD: §5 — колода з 6 карт: 4 військ + 2 заклинання.
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Cards
{
    [CreateAssetMenu(menuName = "Arcane Towers/Deck Data", fileName = "NewDeckData")]
    public class DeckData : ScriptableObject
    {
        public List<CardData> cards = new List<CardData>();

        // Викликається Editor-ом після правки в Inspector; у білді не викликається.
        private void OnValidate()
        {
            int count = cards == null ? 0 : cards.Count;
            if (count != Deck.DeckSize)
            {
                Debug.LogWarning("DeckData '" + name + "': має бути рівно " + Deck.DeckSize + " карт, зараз " + count + ".", this);
            }
        }
    }
}
