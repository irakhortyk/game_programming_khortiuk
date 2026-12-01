// ============================================================
// Клас: BalanceProbe
// Відповідальність: агент-інструмент для балансу v1.2: швидкі серії headless-матчів (BattleSimulator) з конфігурацією в пам'яті — дзеркало сторін
//   на великій вибірці (перевірка перекосу A/B), колода гравця проти колоди ШІ в обидва боки, моно-Гоблін; варіанти даних Гобліна задаються
//   тимчасовою копією UnitData/CardData (асети не змінюються). Друкує підсумки в консоль.
// Хто викликає / від чого залежить: `unity command script run --file AgentScripts/BalanceProbe.cs --entry ArcaneTowers.AgentScripts.BalanceProbe.<Метод>`.
// Ключові правила GDD: §14 «Баланс і тестування» — немає однієї очевидно виграшної стратегії.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class BalanceProbe
    {
        private const string Data = "Assets/_Game/Data/";

        /// <summary>Дзеркало Normal vs Normal (колода ШІ з обох боків) на 200 seed-ах: чи є перекіс сторони.</summary>
        public static void Mirror()
        {
            DeckData ai = Deck("EnemyDeck");
            Series("дзеркало ШІ-колода ×200", ai, ai, 1, 200);
        }

        /// <summary>Дзеркало ще на 400 seed-ах (201…600) — друга незалежна вибірка.</summary>
        public static void Mirror400()
        {
            DeckData ai = Deck("EnemyDeck");
            Series("дзеркало ШІ-колода seed 201–600", ai, ai, 201, 400);
        }

        /// <summary>Поточні дані: колода гравця vs ШІ (обидва боки по 100) і моно-Гоблін.</summary>
        public static void Current() => Goblin("поточний Гоблін", g => { });

        /// <summary>Варіант: Гоблін б'є ще й споруди, ціна 3.</summary>
        public static void AllTargets3() => Goblin("Гоблін: усі цілі, ціна 3", g => g.unit.targets = TargetMask.Ground | TargetMask.Air | TargetMask.Building);

        /// <summary>Варіант: Гоблін б'є ще й споруди, ціна 4.</summary>
        public static void AllTargets4() => Goblin("Гоблін: усі цілі, ціна 4", g => { g.unit.targets = TargetMask.Ground | TargetMask.Air | TargetMask.Building; g.card.cost = 4; });

        /// <summary>Варіант: усі цілі, ціна 3, шкода 65.</summary>
        public static void AllTargets3Dmg65() => Goblin("Гоблін: усі цілі, ціна 3, шкода 65", g => { g.unit.targets = TargetMask.Ground | TargetMask.Air | TargetMask.Building; g.unit.damage = 65f; });

        /// <summary>Варіант: усі цілі, ціна 3, HP 550.</summary>
        public static void AllTargets3Hp550() => Goblin("Гоблін: усі цілі, ціна 3, HP 550", g => { g.unit.targets = TargetMask.Ground | TargetMask.Air | TargetMask.Building; g.unit.maxHp = 550f; });

        private class GoblinCopy { public UnitData unit; public CardData card; }

        // Копії Гобліна (UnitData + CardData) у пам'яті, змінені tweak-ом; колода гравця з копією замість оригіналу.
        private static void Goblin(string name, System.Action<GoblinCopy> tweak)
        {
            DeckData ai = Deck("EnemyDeck"), player = Deck("PlayerDeck");
            CardData orig = player.cards.Find(c => c.cardId == "spearman");
            var g = new GoblinCopy { unit = Object.Instantiate(orig.unit), card = Object.Instantiate(orig) };
            g.card.unit = g.unit;
            tweak(g);
            DeckData p = Object.Instantiate(player);
            p.cards = new List<CardData>(player.cards);
            p.cards[p.cards.IndexOf(orig)] = g.card;
            DeckData mono = ScriptableObject.CreateInstance<DeckData>();
            for (int i = 0; i < ArcaneTowers.Cards.Deck.DeckSize; i++) mono.cards.Add(g.card);
            Out(name + ": " + Series("гравець vs ШІ", p, ai, 1, 100) + " | " + Series("ШІ vs гравець", ai, p, 1, 100)
                + " | " + Series("моно-Гоблін vs ШІ", mono, ai, 1, 50));
            Object.DestroyImmediate(g.unit); Object.DestroyImmediate(g.card); Object.DestroyImmediate(p); Object.DestroyImmediate(mono);
        }

        private static string Series(string name, DeckData a, DeckData b, int firstSeed, int count)
        {
            int wa = 0, wb = 0, dr = 0;
            float towersA = 0f, towersB = 0f, goblinCards = 0f;
            for (int seed = firstSeed; seed < firstSeed + count; seed++)
            {
                SimResult r = BattleSimulator.Run(Config(seed, a, b));
                if (r.outcome == MatchOutcome.PlayerWin) wa++; else if (r.outcome == MatchOutcome.EnemyWin) wb++; else dr++;
                towersA += r.a.towersDestroyedByThisSide; towersB += r.b.towersDestroyedByThisSide;
                if (r.cardsA.TryGetValue("spearman", out int n)) goblinCards += n;
            }
            string s = $"{name}: A {100 * wa / count}% / B {100 * wb / count}% / нічиї {100 * dr / count}%, башти {towersA / count:F2}–{towersB / count:F2}" + (goblinCards > 0 ? $", Гоблін A {goblinCards / count:F1}/матч" : "");
            if (count >= 200) Out(s);
            return s;
        }

        private static SimConfig Config(int seed, DeckData a, DeckData b)
        {
            return new SimConfig
            {
                deckA = a, deckB = b,
                profileA = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/Normal.asset"),
                profileB = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/Normal.asset"),
                rules = AssetDatabase.LoadAssetAtPath<MatchRulesData>(Data + "MatchRules.asset"),
                arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>(Data + "ArenaConfig.asset"),
                tower = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Tower.asset"),
                fortress = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Fortress.asset"),
                seed = seed,
            };
        }

        // Підсумок — у Logs/balance_probe.txt (консоль переповнюють логи кінця матчу) і в консоль.
        private static void Out(string line)
        {
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.AppendAllText("Logs/balance_probe.txt", line + System.Environment.NewLine);
            Debug.Log("BalanceProbe " + line);
        }

        private static DeckData Deck(string name) => AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/" + name + ".asset");
    }
}
