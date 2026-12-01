// ============================================================
// Клас: AIDecisionProbe
// Відповідальність: для E7-T3/E7-T4 (репетиція ШІ) показує в консолі ВСІХ кандидатів ScoreBrain з їхніми score (без шуму) у трьох реальних
//   ситуаціях на арені: A — загроза лівій башті ворога (оборона), B — спокій і дорога карта в руці (накопичення), C — скупчення військ гравця (куля), D — спокій і поранена башта (атака Големом).
//   Контекст будується справжнім AIContext.Build зі сцени; енергія й рука підставляються в контекст (колода гри не змінюється).
//   Обране рішення підтверджується справжнім ScoreBrain.Decide з копією профілю Normal без шуму.
// Хто викликає / від чого залежить: агент у Play після «Грати»: `unity command script run --file AgentScripts/AIDecisionProbe.cs --entry
//   ArcaneTowers.AgentScripts.AIDecisionProbe.<A|B|C>`. ScoreHeuristics, ThreatEvaluator, ClusterFinder, LaneAnalysis — публічні чисті функції.
// Ключові правила GDD: §8 — покращений ШІ оцінює кілька дій і вибирає найкращу.
// ============================================================
using System.Collections.Generic;
using System.Text;
using ArcaneTowers.AI;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class AIDecisionProbe
    {
        private const string Data = "Assets/_Game/Data/";

        /// <summary>A: Воїн і Лучник гравця підійшли до лівої башти ворога. Енергія ШІ 6, рука: Воїн, Лучник, Дрон, Вогняна куля.</summary>
        public static void A()
        {
            Spawn("Warrior", LaneId.Left, new Vector2(-5.5f, 4.5f));
            Spawn("Archer", LaneId.Left, new Vector2(-5.0f, 3.0f));
            Probe("A", 6f, "Warrior", "Archer", "Drone", "Fireball");
        }

        /// <summary>B: на арені спокійно. Енергія ШІ 3, рука: Голем (5), Воїн, Лучник, Лікування.</summary>
        public static void B()
        {
            Probe("B", 3f, "Golem", "Warrior", "Archer", "Heal");
        }

        /// <summary>C: чотири юніти гравця скупчились на лівій дорозі ворожої половини. Енергія ШІ 8, рука: Вогняна куля, Воїн, Лучник, Голем.</summary>
        public static void C()
        {
            Spawn("Warrior", LaneId.Left, new Vector2(-5.5f, 5.0f));
            Spawn("Archer", LaneId.Left, new Vector2(-6.2f, 4.2f));
            Spawn("Archer", LaneId.Left, new Vector2(-4.8f, 4.2f));
            Spawn("Golem", LaneId.Left, new Vector2(-5.5f, 3.6f));
            Probe("C", 8f, "Fireball", "Warrior", "Archer", "Golem");
        }

        /// <summary>D: спокій, ліва башта гравця (для ШІ — ворожа) поранена до 40 %. Енергія ШІ 7, рука: Голем, Воїн, Лучник, Вогняна куля.</summary>
        public static void D()
        {
            Object.FindAnyObjectByType<ArenaInstaller>().Context.GetTower(Team.Player, LaneId.Left).TakeDamage(900f);
            Probe("D", 7f, "Golem", "Warrior", "Archer", "Fireball");
        }

        private static void Spawn(string unit, LaneId lane, Vector2 pos)
        {
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            ctx.Factory.Spawn(AssetDatabase.LoadAssetAtPath<UnitData>(Data + "Units/" + unit + ".asset"), Team.Player, lane, pos);
        }

        private static void Probe(string name, float energy, params string[] hand)
        {
            Time.timeScale = 0f;                                   // ситуація застигає — ніхто не рухається між рахунком і кадром
            var game = Object.FindAnyObjectByType<GameManager>();
            ArenaContext arena = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            AIContext c = AIContext.Build(game.Enemy, game.Player, arena, game);
            c.Energy = energy;
            var cards = new List<CardData>();
            foreach (string id in hand) cards.Add(AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/" + id + ".asset"));
            c.Hand = cards;
            AIProfile p = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AIProfile>(Data + "AI/Normal.asset"));
            p.randomNoise = 0f;
            var sb = new StringBuilder("AIProbe " + name + ": energy " + energy + ", enemies " + c.Enemies.Count + "\n");
            float tl = ThreatEvaluator.LaneThreat(c, LaneId.Left, p.threatRadius), tr = ThreatEvaluator.LaneThreat(c, LaneId.Right, p.threatRadius);
            sb.AppendLine($"  threat L={tl:F2} R={tr:F2}; enemy tower HP L={LaneAnalysis.EnemyTowerHpFraction(c, LaneId.Left):P0} R={LaneAnalysis.EnemyTowerHpFraction(c, LaneId.Right):P0}");
            sb.AppendLine($"  Wait (Save) = {ScoreHeuristics.Save(p, c, Mathf.Max(tl, tr)):F2}");
            for (int i = 0; i < cards.Count; i++) Card(sb, p, c, cards[i], tl, tr);
            AIAction pick = new ScoreBrain(p, new System.Random(1)).Decide(c);
            sb.AppendLine($"  ScoreBrain.Decide → {(pick.wait ? "WAIT " : "PLAY ")}{pick.reason} (score {pick.score:F2})");
            Debug.Log(sb.ToString());
            Object.Destroy(p);
        }

        // Кандидати однієї карти — ті самі формули, що в ScoreBrain (ScoreBrain.cs:81-135), без шуму.
        private static void Card(StringBuilder sb, AIProfile p, AIContext c, CardData card, float tl, float tr)
        {
            float penalty = ScoreHeuristics.CostPenalty(card);
            if (card.cost > c.Energy) { sb.AppendLine($"  {card.cardId}: cost {card.cost} > energy — пропуск"); return; }
            if (card.kind == CardKind.Troop)
            {
                foreach (LaneId lane in new[] { LaneId.Left, LaneId.Right })
                {
                    float threat = lane == LaneId.Left ? tl : tr;
                    if (threat > 0f)
                    {
                        float fit = ScoreHeuristics.CounterFit(c, card, lane, p.threatRadius);
                        sb.AppendLine($"  {card.cardId} оборона {lane}: {p.defenseWeight} × {threat:F2} × fit {fit} − {penalty:F1} = {ScoreHeuristics.Defense(p, threat, fit) - penalty:F2}");
                    }
                    if (c.Energy - card.cost < p.minEnergyReserve)
                    {
                        sb.AppendLine($"  {card.cardId} атака {lane}: резерв ({c.Energy} − {card.cost} < {p.minEnergyReserve}) — пропуск");
                        continue;
                    }
                    float attack = ScoreHeuristics.Attack(p, c, lane, tl + tr), siege = ScoreHeuristics.SiegeFactor(p, card);
                    sb.AppendLine($"  {card.cardId} атака {lane}: {attack:F2} × siege {siege} − {penalty:F1} = {attack * siege - penalty:F2}");
                }
                return;
            }
            if (card.spell.effect == SpellEffect.Damage)
            {
                bool any = ClusterFinder.BestCluster(c.Enemies, card.spell.radius, out Vector2 at, out int n, out float cost);
                sb.AppendLine(any
                    ? $"  {card.cardId}: кластер {n} юн. (ціна {cost}) у {at}, мін. {p.minClusterCountForSpell} → {ScoreHeuristics.Fireball(p, n, cost) - penalty:F2}{(n < p.minClusterCountForSpell ? " (замалий — Wait)" : "")}"
                    : $"  {card.cardId}: ворогів нема — Wait");
                return;
            }
            var hurt = new List<UnitSnapshot>();
            foreach (UnitSnapshot u in c.Own) if (u.HpFraction <= ScoreHeuristics.HurtFraction) hurt.Add(u);
            sb.AppendLine($"  {card.cardId}: поранених {hurt.Count}, мін. {ScoreHeuristics.MinHealCount(p)} → {(hurt.Count < ScoreHeuristics.MinHealCount(p) ? "Wait" : "кандидат")}");
        }
    }
}
