// ============================================================
// Клас: SimulationTests
// Відповідальність: перевіряє headless-симулятор на реальних асетах Data/: один матч Нормально проти Нормально завершується (outcome ≠ None, без
//   винятків, < 5 с реального часу — у логу); той самий seed дає той самий результат; Explicit-прогін 100 матчів пише CSV у Logs/sim_<дата>.csv
//   і друкує частки результатів.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). AssetDatabase для асетів; BattleSimulator; після кожного тесту статика чиста.
// Ключові правила GDD: §Р3 — симуляція без Play можлива завдяки Init/Tick; §Р6 — баланс числами (E6-T2 використовує цей прогін).
// ============================================================
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using NUnit.Framework;
using UnityEditor;

namespace ArcaneTowers.Tests
{
    public class SimulationTests
    {
        private const string Data = "Assets/_Game/Data/";

        public static SimConfig DefaultConfig(int seed, string profileA = "Normal", string profileB = "Normal")
        {
            return new SimConfig
            {
                deckA = AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/PlayerDeck.asset"),
                deckB = AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/EnemyDeck.asset"),
                profileA = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/" + profileA + ".asset"),
                profileB = AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/" + profileB + ".asset"),
                rules = AssetDatabase.LoadAssetAtPath<MatchRulesData>(Data + "MatchRules.asset"),
                arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>(Data + "ArenaConfig.asset"),
                tower = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Tower.asset"),
                fortress = AssetDatabase.LoadAssetAtPath<TowerData>(Data + "Towers/Fortress.asset"),
                seed = seed,
            };
        }

        [Test]
        public void SingleMatchCompletes()
        {
            SimConfig cfg = DefaultConfig(7);
            Assert.IsNotNull(cfg.deckA); Assert.IsNotNull(cfg.profileA); Assert.IsNotNull(cfg.rules); Assert.IsNotNull(cfg.arena); Assert.IsNotNull(cfg.tower);
            var sw = Stopwatch.StartNew();
            SimResult r = BattleSimulator.Run(cfg);
            sw.Stop();
            UnityEngine.Debug.Log("Sim seed 7: " + r.Summary() + "; кроків " + r.steps + "; реальний час " + sw.ElapsedMilliseconds + " мс");
            Assert.AreNotEqual(MatchOutcome.None, r.outcome);
            Assert.Greater(r.duration, 0f);
            Assert.LessOrEqual(r.duration, cfg.rules.matchDuration + cfg.dt);
            Assert.Greater(r.TotalCardsA + r.TotalCardsB, 0, "ШІ мав зіграти хоч карту");
            Assert.AreEqual(0, UnitRegistry.All.Count, "після симуляції реєстр порожній");
            Assert.IsNull(UnityEngine.GameObject.Find("Sim"), "світ симуляції прибрано");
            Assert.Less(sw.ElapsedMilliseconds, 5000, "матч має симулюватися менш як за 5 с");
        }

        [Test]
        public void Deterministic_SameSeedSameResult()
        {
            SimResult r1 = BattleSimulator.Run(DefaultConfig(42));
            SimResult r2 = BattleSimulator.Run(DefaultConfig(42));
            Assert.AreEqual(r1.outcome, r2.outcome);
            Assert.AreEqual(r1.steps, r2.steps);
            Assert.AreEqual(r1.a.totalStructureHp, r2.a.totalStructureHp, 0.001f);
            Assert.AreEqual(r1.b.totalStructureHp, r2.b.totalStructureHp, 0.001f);
            Assert.AreEqual(r1.CsvRow(), r2.CsvRow());
            SimResult r3 = BattleSimulator.Run(DefaultConfig(43));
            Assert.AreNotEqual(r1.CsvRow(), r3.CsvRow(), "інший seed — інший матч");
        }

        [Test, Explicit("Довгий прогін: 100 матчів → Logs/sim_<дата>.csv")]
        public void Run100Matches()
        {
            Directory.CreateDirectory("Logs");
            string path = "Logs/sim_" + System.DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
            var csv = new StringBuilder();
            csv.AppendLine(SimResult.CsvHeader);
            var outcomes = new Dictionary<MatchOutcome, int>();
            float duration = 0f;
            var sw = Stopwatch.StartNew();
            for (int seed = 1; seed <= 100; seed++)
            {
                SimResult r = BattleSimulator.Run(DefaultConfig(seed));
                csv.AppendLine(r.CsvRow());
                outcomes.TryGetValue(r.outcome, out int n);
                outcomes[r.outcome] = n + 1;
                duration += r.duration;
            }
            File.WriteAllText(path, csv.ToString(), new UTF8Encoding(false));
            var sb = new StringBuilder("Sim 100 (Normal vs Normal): ");
            foreach (KeyValuePair<MatchOutcome, int> kv in outcomes) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
            sb.Append("| середня тривалість ").Append((duration / 100f).ToString("F0")).Append(" с | ").Append(sw.ElapsedMilliseconds / 1000).Append(" с реального часу → ").Append(path);
            UnityEngine.Debug.Log(sb.ToString());
            Assert.IsTrue(File.Exists(path));
        }
    }
}
