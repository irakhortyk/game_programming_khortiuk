// ============================================================
// Клас: SimProbe
// Відповідальність: діагностика headless-симулятора (E6-T1) без Play: ганяє по одному матчу для пар профілів (Normal/Normal, Easy/Normal, Normal/Hard,
//   Hard/Hard, Easy/Easy) і друкує SimResult.Summary (зі спавнами/смертями по сторонах) та розклад карт — щоб переконатися, що обидві сторони
//   реально воюють (дзеркалення працює), і побачити перший зріз балансу для E6-T2.
// Хто викликає / від чого залежить: агент: `unity command script run --file AgentScripts/SimProbe.cs --entry ArcaneTowers.AgentScripts.SimProbe.Run`.
//   BattleSimulator, AssetDatabase (асети Data/).
// Ключові правила GDD: §Р6 — баланс числами.
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class SimProbe
    {
        private const string Data = "Assets/_Game/Data/";
        /// <summary>П'ять матчів з різними парами профілів, seed 11; лог — підсумок і лічильники подій.</summary>
        public static void Run()
        {
            string[][] pairs = { new[] { "Normal", "Normal" }, new[] { "Easy", "Normal" }, new[] { "Normal", "Hard" }, new[] { "Hard", "Hard" }, new[] { "Easy", "Easy" } };
            foreach (string[] p in pairs)
            {
                SimConfig cfg = Config(11, p[0], p[1]);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                SimResult r = BattleSimulator.Run(cfg);
                Debug.Log("SimProbe " + p[0] + " vs " + p[1] + ": " + r.Summary() + " | " + sw.ElapsedMilliseconds + " мс | A: " + Cards(r.cardsA) + " | B: " + Cards(r.cardsB));
            }
        }

        /// <summary>Easy vs Easy для seed 1..6 — перевірка, що дві сторони з RandomBrain не дзеркальні (різні HP).</summary>
        public static void EasyMirror()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                SimResult r = BattleSimulator.Run(Config(seed, "Easy", "Easy"));
                Debug.Log("SimProbe Easy vs Easy seed " + seed + ": " + r.Summary());
            }
        }

        private static string Cards(System.Collections.Generic.Dictionary<string, int> d)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in d) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
            return sb.ToString().TrimEnd();
        }

        private static SimConfig Config(int seed, string a, string b)
        {
            return new SimConfig
            {
                deckA = AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/PlayerDeck.asset"),
                deckB = AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/EnemyDeck.asset"),
                profileA = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/" + a + ".asset"),
                profileB = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/" + b + ".asset"),
                rules = AssetDatabase.LoadAssetAtPath<MatchRulesData>(Data + "MatchRules.asset"),
                arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>(Data + "ArenaConfig.asset"),
                tower = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Tower.asset"),
                fortress = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Fortress.asset"),
                seed = seed,
            };
        }
    }
}
