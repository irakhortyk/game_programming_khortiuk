// ============================================================
// Клас: DeckTests
// Відповідальність: перевіряє Deck: 4/2 після створення, цикл Play (слот ← голова черги, зіграна → хвіст), 6 розіграшів = повний цикл,
//   детермінованість за seed, виняток на поганий індекс, подія Changed, виняток на не-6 карт.
// Хто викликає / від чого залежить: Unity Test Runner; CardData створюється через CreateInstance і знищується в TearDown.
// Ключові правила GDD: §5 — 6 карт, 4 в руці, 2 в черзі; використана карта йде в кінець черги.
// ============================================================
using System;
using System.Collections.Generic;
using ArcaneTowers.Cards;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class DeckTests
    {
        private readonly List<CardData> _cards = new List<CardData>();

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < Deck.DeckSize; i++)
            {
                var c = ScriptableObject.CreateInstance<CardData>();
                c.cardId = "c" + i;
                _cards.Add(c);
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CardData c in _cards)
            {
                UnityEngine.Object.DestroyImmediate(c);
            }
            _cards.Clear();
        }

        private Deck NewDeck(int seed = 7) => new Deck(_cards, new System.Random(seed));

        [Test]
        public void Ctor_FourInHand_TwoInQueue_AllSixDistinct()
        {
            Deck deck = NewDeck();
            Assert.AreEqual(Deck.HandSize, deck.Hand.Count);
            var seen = new HashSet<CardData>(deck.Hand);
            Assert.AreEqual(4, seen.Count, "у руці мають бути 4 різні карти");
            CardData q0 = deck.NextInQueue;
            Assert.IsFalse(seen.Contains(q0), "голова черги не має бути в руці");
            deck.Play(0);
            CardData q1 = deck.NextInQueue;
            Assert.IsFalse(seen.Contains(q1));
            Assert.AreNotSame(q0, q1);
        }

        [Test]
        public void Play_SlotGetsQueueHead_PlayedGoesToQueueTail()
        {
            Deck deck = NewDeck();
            CardData expectedInSlot = deck.NextInQueue;
            CardData before = deck.Hand[1];
            CardData played = deck.Play(1);
            Assert.AreSame(before, played);
            Assert.AreSame(expectedInSlot, deck.Hand[1]);
            Assert.AreNotSame(played, deck.NextInQueue, "зіграна — остання в черзі, не перша");
            deck.Play(0);                                   // голова черги пішла в слот 0 — тепер зіграна попереду
            Assert.AreSame(played, deck.NextInQueue);
        }

        [Test]
        public void SixPlays_EachCardPlayedOnce_ReturnsToSameCycle()
        {
            Deck deck = NewDeck();
            var handBefore = new List<CardData>(deck.Hand);
            CardData queueHeadBefore = deck.NextInQueue;
            var played = new HashSet<CardData>();
            int[] slots = { 0, 1, 2, 3, 0, 1 };
            foreach (int s in slots)
            {
                played.Add(deck.Play(s));
            }
            Assert.AreEqual(Deck.DeckSize, played.Count, "кожна з 6 карт зіграна рівно раз");
            CollectionAssert.AreEquivalent(handBefore, deck.Hand);
            Assert.AreSame(queueHeadBefore, deck.NextInQueue);
        }

        [Test]
        public void SameSeed_SameOrder()
        {
            Deck a = NewDeck(42);
            Deck b = NewDeck(42);
            for (int i = 0; i < Deck.HandSize; i++)
            {
                Assert.AreSame(a.Hand[i], b.Hand[i]);
            }
            Assert.AreSame(a.NextInQueue, b.NextInQueue);
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void Play_BadIndex_Throws(int index)
        {
            Deck deck = NewDeck();
            Assert.Throws<ArgumentOutOfRangeException>(() => deck.Play(index));
        }

        [Test]
        public void Play_RaisesChanged()
        {
            Deck deck = NewDeck();
            int calls = 0;
            deck.Changed += () => calls++;
            deck.Play(2);
            deck.Play(3);
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void Ctor_NotSixCards_Throws()
        {
            var five = _cards.GetRange(0, 5);
            Assert.Throws<ArgumentException>(() => new Deck(five, new System.Random(1)));
        }
    }
}
