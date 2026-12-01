// ============================================================
// Клас: ScoreBrain
// Відповідальність: покращений ШІ: будує кандидатів (Wait + для кожної доступної карти оборона/атака по обох дорогах або заклинання в кластер),
//   рахує лінійний score через ScoreHeuristics, додає шум ± randomNoise і повертає найкращого. Один крок, без пошуку в глибину; кожен вибір має reason.
// Хто викликає / від чого залежить: AIController.Tick → Decide(AIContext). AIProfile (ваги), ThreatEvaluator, LaneAnalysis, ClusterFinder, ScoreHeuristics,
//   System.Random(seed). ScoreBrainTests.
// Ключові правила GDD: §8 «Покращений ШІ»: оцінює кілька можливих дій і вибирає ту, що має найвищу оцінку.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public class ScoreBrain : IAIBrain
    {
        private static readonly LaneId[] Lanes = { LaneId.Left, LaneId.Right };

        private readonly AIProfile _p;
        private readonly System.Random _rng;

        public ScoreBrain(AIProfile profile, System.Random rng)
        {
            _p = profile;
            _rng = rng;
        }

        public AIAction Decide(AIContext c)
        {
            float threatLeft = ThreatEvaluator.LaneThreat(c, LaneId.Left, _p.threatRadius);
            float threatRight = ThreatEvaluator.LaneThreat(c, LaneId.Right, _p.threatRadius);
            float maxThreat = Mathf.Max(threatLeft, threatRight);
            float totalThreat = threatLeft + threatRight;
            AIAction best = AIAction.Wait("чекаю");
            best.score = Noisy(ScoreHeuristics.Save(_p, c, maxThreat));
            for (int i = 0; i < c.Hand.Count; i++)
            {
                CardData card = c.Hand[i];
                if (card.cost > c.Energy)
                {
                    continue;
                }
                if (card.kind == CardKind.Troop)
                {
                    foreach (LaneId lane in Lanes)
                    {
                        Consider(ref best, DefenseCandidate(c, card, i, lane, lane == LaneId.Left ? threatLeft : threatRight));
                        Consider(ref best, AttackCandidate(c, card, i, lane, totalThreat));
                    }
                }
                else
                {
                    Consider(ref best, card.spell.effect == SpellEffect.Damage ? FireballCandidate(c, card, i) : HealCandidate(c, card, i));
                }
            }
            return best;
        }

        // Кандидат замінює найкращого, якщо його зашумлений score більший. Wait-кандидати (нема сенсу) пропускаються.
        private void Consider(ref AIAction best, AIAction candidate)
        {
            if (candidate.wait)
            {
                return;
            }
            candidate.score = Noisy(candidate.score);
            if (candidate.score > best.score)
            {
                best = candidate;
            }
        }

        // score × (1 + rng(−noise; +noise)) — щоб ШІ не був ідеально передбачуваним.
        private float Noisy(float score)
        {
            float noise = ((float)_rng.NextDouble() * 2f - 1f) * _p.randomNoise;
            return score * (1f + noise);
        }

        private AIAction DefenseCandidate(AIContext c, CardData card, int index, LaneId lane, float threat)
        {
            if (threat <= 0f)
            {
                return AIAction.Wait("нема загрози");
            }
            float fit = ScoreHeuristics.CounterFit(c, card, lane, _p.threatRadius);
            float score = ScoreHeuristics.Defense(_p, threat, fit) - ScoreHeuristics.CostPenalty(card);
            return AIAction.Play(index, ScoreHeuristics.DefencePoint(c, lane), score, "оборона " + lane + ": " + card.cardId + " проти загрози " + threat.ToString("F1") + (fit < 1f ? " (погана відповідь)" : ""));
        }

        private AIAction AttackCandidate(AIContext c, CardData card, int index, LaneId lane, float totalThreat)
        {
            if (c.Energy - card.cost < _p.minEnergyReserve)
            {
                return AIAction.Wait("резерв енергії");
            }
            float score = ScoreHeuristics.Attack(_p, c, lane, totalThreat) * ScoreHeuristics.SiegeFactor(_p, card) - ScoreHeuristics.CostPenalty(card);
            int hpPercent = Mathf.RoundToInt(LaneAnalysis.EnemyTowerHpFraction(c, lane) * 100f);
            return AIAction.Play(index, ScoreHeuristics.AttackPoint(c, lane), score, "атака " + lane + ": " + card.cardId + " (башта " + hpPercent + "%)");
        }

        private AIAction FireballCandidate(AIContext c, CardData card, int index)
        {
            if (!ClusterFinder.BestCluster(c.Enemies, card.spell.radius, out Vector2 center, out int count, out float totalCost))
            {
                return AIAction.Wait("нема ворогів");
            }
            float score = ScoreHeuristics.Fireball(_p, count, totalCost) - ScoreHeuristics.CostPenalty(card);
            return count >= _p.minClusterCountForSpell
                ? AIAction.Play(index, center, score, card.cardId + " у кластер з " + count + " (ціна " + totalCost + ")")
                : AIAction.Wait("замалий кластер");
        }

        private AIAction HealCandidate(AIContext c, CardData card, int index)
        {
            var hurt = new List<UnitSnapshot>();
            foreach (UnitSnapshot u in c.Own)
            {
                if (u.HpFraction <= ScoreHeuristics.HurtFraction)
                {
                    hurt.Add(u);
                }
            }
            if (!ClusterFinder.BestCluster(hurt, card.spell.radius, out Vector2 center, out int count, out float totalCost))
            {
                return AIAction.Wait("нема поранених");
            }
            if (count < ScoreHeuristics.MinHealCount(_p))
            {
                return AIAction.Wait("замало поранених");   // E6-B1: один поранений — не лікуємо
            }
            float score = ScoreHeuristics.Heal(_p, totalCost) - ScoreHeuristics.CostPenalty(card);
            return AIAction.Play(index, center, score, card.cardId + " на " + count + " поранених");
        }
    }
}
