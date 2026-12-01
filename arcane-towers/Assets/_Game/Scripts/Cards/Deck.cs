// ============================================================
// Клас: Deck
// Відповідальність: стан колоди однієї сторони під час матчу: тасування 6 карт, рука з 4 стабільних слотів, черга з 2.
//   Play(i) кладе зіграну карту в кінець черги, а в слот i ставить першу з черги. Чистий клас без Unity-об'єктів.
// Хто викликає / від чого залежить: PlayerSide / AIController створюють з DeckData.cards і System.Random (seed); CardPlayService викликає Play;
//   HUD підписується на Changed і читає Hand/NextInQueue. DeckTests.
// Ключові правила GDD: §5 — 6 карт, 4 доступні, 2 в черзі; використана карта йде в кінець черги, на її місце — перша з черги.
// ============================================================
using System;
using System.Collections.Generic;

namespace ArcaneTowers.Cards
{
    public class Deck
    {
        public const int DeckSize = 6;   // §5
        public const int HandSize = 4;   // §5; у черзі DeckSize − HandSize = 2

        private readonly CardData[] _cards = new CardData[DeckSize];   // усі 6 у початковому порядку (ШІ бере звідси ціни юнітів)
        private readonly CardData[] _hand = new CardData[HandSize];
        private readonly Queue<CardData> _queue = new Queue<CardData>();

        /// <summary>Рука: 4 слоти, індекс слота не змінюється між розіграшами.</summary>
        public IReadOnlyList<CardData> Hand => _hand;

        /// <summary>Усі 6 карт колоди (не тасовані).</summary>
        public IReadOnlyList<CardData> Cards => _cards;

        /// <summary>Карта, що зайде в руку наступною.</summary>
        public CardData NextInQueue => _queue.Peek();

        /// <summary>Після кожного Play: змінилися рука й черга.</summary>
        public event Action Changed;

        /// <summary>Тасує six (Фішера–Єйтса на rng), перші 4 — у руку, решта 2 — у чергу.</summary>
        public Deck(IReadOnlyList<CardData> six, Random rng)
        {
            if (six == null || six.Count != DeckSize)
            {
                throw new ArgumentException("Deck: потрібно рівно " + DeckSize + " карт.", nameof(six));
            }
            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }
            for (int i = 0; i < DeckSize; i++)
            {
                _cards[i] = six[i];
            }
            var order = new List<CardData>(six);
            Shuffle(order, rng);
            for (int i = 0; i < HandSize; i++)
            {
                _hand[i] = order[i];
            }
            for (int i = HandSize; i < DeckSize; i++)
            {
                _queue.Enqueue(order[i]);
            }
        }

        /// <summary>Розігрує карту зі слота handIndex (0..3) і повертає її. Слот одразу отримує першу карту черги.</summary>
        public CardData Play(int handIndex)
        {
            if (handIndex < 0 || handIndex >= HandSize)
            {
                throw new ArgumentOutOfRangeException(nameof(handIndex), handIndex, "Deck: індекс слота поза 0.." + (HandSize - 1) + ".");
            }
            CardData played = _hand[handIndex];
            _hand[handIndex] = _queue.Dequeue();
            _queue.Enqueue(played);
            Changed?.Invoke();
            return played;
        }

        // Тасування Фішера–Єйтса: кожна перестановка рівноймовірна; детерміноване для заданого seed.
        private static void Shuffle(List<CardData> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                CardData tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
