// ============================================================
// Клас: BalanceReport
// Відповідальність: Explicit-звіт балансу (E6-T2): серії по 50 headless-матчів — (а) Normal vs Normal з повними колодами, (б) шість моно-колод
//   (6 копій однієї карти, профіль Normal) проти повної колоди Normal, (в) Hard vs Easy в обидва боки. v1.1: колода гравця (з Гобліном) проти колоди ШІ
//   в обидва боки й моно-Гоблін. Для кожної серії — частка перемог A/B, нічиїх,
//   середня тривалість, частка матчів за часом, середні знищені башти й HP, використання карт, шкода спорудам за джерелом. Пише Markdown-таблиці у Logs/balance_<дата>.md
//   (підсумок переноситься в docs/BALANCE.md) і друкує рядок на серію в консоль.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode, лише з --include-explicit). BattleSimulator, SimulationTests.DefaultConfig (асети Data/).
// Ключові правила GDD: §Р6 — стартовий баланс і перевірка на домінантну стратегію; критерії тікета E6-T2 (моно ≤ 60 %, нічиїх < 25 %, матч > 150 с, Hard > Easy).
// ============================================================
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class BalanceReport
    {
        private const int MatchesPerSeries = 50;
        private static readonly string[] MonoCards = { "warrior", "archer", "golem", "drone", "fireball", "heal", "spearman" };   // spearman — «Гоблін» (v1.1, лише в колоді гравця)

        private readonly List<DeckData> _tempDecks = new List<DeckData>();

        [Test, Explicit("Довгий прогін: ~700 матчів → Logs/balance_<дата>.md")]
        public void Run()
        {
            Directory.CreateDirectory("Logs");
            string path = "Logs/balance_" + System.DateTime.Now.ToString("yyyyMMdd_HHmm") + ".md";
            var md = new StringBuilder("# Звіт балансу " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
            md.Append(SeriesStats.Header);
            SimConfig baseCfg = SimulationTests.DefaultConfig(1);
            DeckData full = baseCfg.deckB;
            DeckData player = baseCfg.deckA;   // v1.1: у гравця Гоблін замість Лікування
            try
            {
                Series(md, "Normal vs Normal (повні)", full, full, "Normal", "Normal");
                Series(md, "колода гравця vs колода ШІ", player, full, "Normal", "Normal");
                Series(md, "колода ШІ vs колода гравця", full, player, "Normal", "Normal");
                foreach (string id in MonoCards)
                {
                    Series(md, "моно " + id + " vs повна", Mono(full, player, id), full, "Normal", "Normal");
                }
                Series(md, "Hard vs Easy", full, full, "Hard", "Easy");
                Series(md, "Easy vs Hard", full, full, "Easy", "Hard");
            }
            finally
            {
                foreach (DeckData d in _tempDecks) Object.DestroyImmediate(d);
            }
            File.WriteAllText(path, md.ToString(), new UTF8Encoding(false));
            Debug.Log("BalanceReport → " + path);
            Assert.IsTrue(File.Exists(path));
        }

        private void Series(StringBuilder md, string name, DeckData deckA, DeckData deckB, string profileA, string profileB)
        {
            var stats = new SeriesStats(name);
            SimConfig first = SimulationTests.DefaultConfig(1, profileA, profileB);
            stats.SetStructureMax(first.tower.maxHp * 2f + first.fortress.maxHp);
            for (int seed = 1; seed <= MatchesPerSeries; seed++)
            {
                SimConfig cfg = SimulationTests.DefaultConfig(seed, profileA, profileB);
                cfg.deckA = deckA;
                cfg.deckB = deckB;
                stats.Add(BattleSimulator.Run(cfg), cfg.rules.matchDuration);
            }
            md.Append(stats.Row());
            Debug.Log(stats.Line());
        }

        // Моно-колода: 6 копій однієї карти повної колоди (DeckData у пам'яті, не асет — нових карт не створюємо).
        private DeckData Mono(DeckData full, DeckData player, string cardId)
        {
            CardData card = full.cards.Find(c => c.cardId == cardId) ?? player.cards.Find(c => c.cardId == cardId);
            Assert.IsNotNull(card, "у повній колоді нема карти " + cardId);
            var deck = ScriptableObject.CreateInstance<DeckData>();
            deck.name = "Mono_" + cardId;
            for (int i = 0; i < Deck.DeckSize; i++) deck.cards.Add(card);
            _tempDecks.Add(deck);
            return deck;
        }

        // Агрегати однієї серії.
        private class SeriesStats
        {
            public static string Header => "| Серія | Матчів | A виграв | B виграв | Нічиїх | Сер. тривалість, с | За часом | Башти A–B (сер.) | HP A–B (сер.) | Карти A | Карти B | Шкода спорудам від A | Шкода спорудам від B |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|\n";

            private readonly string _name;
            private int _n, _winA, _winB, _draw, _timedOut;
            private float _duration, _towersA, _towersB, _hpA, _hpB;
            private readonly Dictionary<string, int> _cardsA = new Dictionary<string, int>(), _cardsB = new Dictionary<string, int>();
            private readonly Dictionary<string, float> _dmgA = new Dictionary<string, float>(), _dmgB = new Dictionary<string, float>();
            private float _structureMax;   // 2 башти + фортеця однієї сторони на старті

            public SeriesStats(string name) { _name = name; }

            public void Add(SimResult r, float matchDuration)
            {
                _n++;
                if (r.outcome == MatchOutcome.PlayerWin) _winA++; else if (r.outcome == MatchOutcome.EnemyWin) _winB++; else _draw++;
                if (r.duration >= matchDuration - 0.01f) _timedOut++;
                _duration += r.duration; _towersA += r.a.towersDestroyedByThisSide; _towersB += r.b.towersDestroyedByThisSide; _hpA += r.a.totalStructureHp; _hpB += r.b.totalStructureHp;
                Merge(_cardsA, r.cardsA); Merge(_cardsB, r.cardsB);
                MergeF(_dmgA, r.structureDamageByA); MergeF(_dmgB, r.structureDamageByB);
            }

            public void SetStructureMax(float max) { _structureMax = max; }

            public string Row()
            {
                return "| " + _name + " | " + _n + " | " + Pct(_winA) + " | " + Pct(_winB) + " | " + Pct(_draw) + " | " + F(_duration / _n, "F0") + " | " + Pct(_timedOut)
                    + " | " + F(_towersA / _n, "F2") + "–" + F(_towersB / _n, "F2") + " | " + F(_hpA / _n, "F0") + "–" + F(_hpB / _n, "F0") + " | " + Cards(_cardsA) + " | " + Cards(_cardsB) + " | " + Damage(_dmgA, _hpB) + " | " + Damage(_dmgB, _hpA) + " |\n";
            }

            public string Line()
            {
                return "Balance " + _name + ": A " + Pct(_winA) + " / B " + Pct(_winB) + " / нічиї " + Pct(_draw) + ", " + F(_duration / _n, "F0") + " с, башти " + F(_towersA / _n, "F2") + "–" + F(_towersB / _n, "F2");
            }

            private string Pct(int k) => (100f * k / _n).ToString("F0", CultureInfo.InvariantCulture) + " %";
            private static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture);

            private static void Merge(Dictionary<string, int> into, Dictionary<string, int> from)
            {
                foreach (KeyValuePair<string, int> kv in from) { into.TryGetValue(kv.Key, out int n); into[kv.Key] = n + kv.Value; }
            }

            private static void MergeF(Dictionary<string, float> into, Dictionary<string, float> from)
            {
                foreach (KeyValuePair<string, float> kv in from) { into.TryGetValue(kv.Key, out float n); into[kv.Key] = n + kv.Value; }
            }

            // Середня за матч шкода спорудам суперника за типом юніта; «решта» = усе інше (заклинання) = (max − HP у кінці) − сума від юнітів.
            private string Damage(Dictionary<string, float> d, float victimHpSum)
            {
                var sb = new StringBuilder();
                float units = 0f;
                foreach (KeyValuePair<string, float> kv in d) { sb.Append(kv.Key).Append(' ').Append(F(kv.Value / _n, "F0")).Append("; "); units += kv.Value; }
                float rest = _structureMax - victimHpSum / _n - units / _n;
                sb.Append("решта ").Append(F(rest, "F0"));
                return sb.ToString();
            }

            private string Cards(Dictionary<string, int> d)
            {
                var sb = new StringBuilder();
                foreach (KeyValuePair<string, int> kv in d) sb.Append(kv.Key).Append(' ').Append(F((float)kv.Value / _n, "F1")).Append("; ");
                return sb.ToString().TrimEnd(' ', ';');
            }
        }
    }
}
