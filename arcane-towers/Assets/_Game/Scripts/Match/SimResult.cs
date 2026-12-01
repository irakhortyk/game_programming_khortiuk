// ============================================================
// Клас: SimResult
// Відповідальність: підсумок одного симульованого матчу: результат, тривалість, зрізи сторін (знищені башти, HP споруд), зіграні карти за cardId
//   для кожної сторони, спавни/смерті юнітів по сторонах, шкода спорудам за джерелом (тип юніта; решта — заклинання), енергія, що «згоріла» на стелі, кількість кроків; CsvHeader/CsvRow — рядок для звіту балансу.
// Хто викликає / від чого залежить: BattleSimulator.Run заповнює; SimulationTests і E6-T2 читають/пишуть CSV.
// Ключові правила GDD: §Р6 — баланс перевіряється числами, не на око.
// ============================================================
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ArcaneTowers.Match
{
    public class SimResult
    {
        public MatchOutcome outcome;
        public float duration;                 // с ігрового часу
        public int steps;
        public SideSnapshot a;                 // Team.Player
        public SideSnapshot b;                 // Team.Enemy
        public float wastedEnergyA;
        public float wastedEnergyB;
        public int spawnedA, spawnedB;         // юнітів викликано (лічильник UnitSpawned)
        public int diedA, diedB;               // юнітів загинуло (UnitDied)
        public readonly Dictionary<string, float> structureDamageByA = new Dictionary<string, float>();   // шкода спорудам B від юнітів A, за displayName
        public readonly Dictionary<string, float> structureDamageByB = new Dictionary<string, float>();
        public readonly Dictionary<string, int> cardsA = new Dictionary<string, int>();
        public readonly Dictionary<string, int> cardsB = new Dictionary<string, int>();
        public int seed;

        public int TotalCardsA => Sum(cardsA);
        public int TotalCardsB => Sum(cardsB);

        public static string CsvHeader => "seed;outcome;duration;towersA;towersB;hpA;hpB;cardsA;cardsB;spawnedA;spawnedB;diedA;diedB;wastedA;wastedB;steps";

        /// <summary>Рядок CSV (роздільник «;», крапка як десятковий знак).</summary>
        public string CsvRow()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            return string.Join(";", seed.ToString(inv), outcome.ToString(), duration.ToString("F1", inv),
                a.towersDestroyedByThisSide.ToString(inv), b.towersDestroyedByThisSide.ToString(inv),
                a.totalStructureHp.ToString("F0", inv), b.totalStructureHp.ToString("F0", inv),
                TotalCardsA.ToString(inv), TotalCardsB.ToString(inv),
                spawnedA.ToString(inv), spawnedB.ToString(inv), diedA.ToString(inv), diedB.ToString(inv),
                wastedEnergyA.ToString("F1", inv), wastedEnergyB.ToString("F1", inv), steps.ToString(inv));
        }

        /// <summary>Короткий підсумок для логу: результат, час, башти, HP, карти.</summary>
        public string Summary()
        {
            var sb = new StringBuilder();
            sb.Append(outcome).Append(" за ").Append(duration.ToString("F0", CultureInfo.InvariantCulture)).Append(" с; башти ")
              .Append(a.towersDestroyedByThisSide).Append('–').Append(b.towersDestroyedByThisSide)
              .Append("; HP ").Append(a.totalStructureHp.ToString("F0", CultureInfo.InvariantCulture)).Append('–').Append(b.totalStructureHp.ToString("F0", CultureInfo.InvariantCulture))
              .Append("; карт ").Append(TotalCardsA).Append('–').Append(TotalCardsB)
              .Append("; юнітів ").Append(spawnedA).Append('–').Append(spawnedB).Append(", загинуло ").Append(diedA).Append('–').Append(diedB)
              .Append("; згоріло ").Append(wastedEnergyA.ToString("F1", CultureInfo.InvariantCulture)).Append('–').Append(wastedEnergyB.ToString("F1", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static int Sum(Dictionary<string, int> d)
        {
            int n = 0;
            foreach (int v in d.Values) n += v;
            return n;
        }
    }
}
