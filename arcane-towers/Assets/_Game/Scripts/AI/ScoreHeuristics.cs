// ============================================================
// Клас: ScoreHeuristics
// Відповідальність: чисті формули score для ScoreBrain — кожен доданок окремим методом із коментарем «навіщо»: оборона, відповідність карти загрозі,
//   атака слабшої дороги (× SiegeFactor для Голема, E6-B1), Вогняна куля в кластер, Лікування (≥ MinHealCount поранених), «почекати на дорогу карту», штраф за ціну;
//   а також точки розміщення (оборона/атака) в межах зони.
// Хто викликає / від чого залежить: ScoreBrain. Читає AIProfile (ваги), AIContext, ThreatEvaluator/LaneAnalysis, DeployRules (зони). ScoreBrainTests.
// Ключові правила GDD: §8 «Покращений ШІ»: захищається біля башти, атакує слабшу башту, накопичує на сильні карти, заклинання проти груп, score-based вибір.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public static class ScoreHeuristics
    {
        public const float CostPenaltyPerEnergy = 0.1f;      // штраф −cost × 0,1: за рівних оцінок дешевша карта краща
        public const float PoorCounterFit = 0.2f;            // карта не може бити цей тип загрози (Воїн проти Дрона)
        public const float SmallThreat = 1f;                 // «загроза мала» — менше одного дешевого юніта поруч
        public const float AttackBase = 0.5f;                // атакуємо навіть повну башту; слабша — сильніше (відхилення від тікета: інакше ШІ не нападає першим)
        public const float CalmFactorWhenThreatened = 0.3f;  // під загрозою атака втричі менш приваблива
        public const float HurtFraction = 0.6f;              // «поранений» — ≤ 60 % HP
        public const float HealScale = 0.5f;                 // лікування вдвічі слабше за кулю при тій самій ціні кластера
        public const float BridgeOffset = 1.5f;              // точка атаки: за 1,5 тайла від краю річки на своєму боці
        private const float ZoneInset = 0.1f;

        /// <summary>Оборона = defenseWeight × загроза дорозі × відповідність карти.</summary>
        public static float Defense(AIProfile p, float threat, float counterFit)
        {
            return p.defenseWeight * threat * counterFit;
        }

        /// <summary>1, якщо маска карти покриває тип загрози (Air при Дронах, Ground — завжди для юнітів); інакше 0,2.</summary>
        public static float CounterFit(AIContext c, CardData card, LaneId lane, float radius)
        {
            TargetMask mask = card.unit.targets;
            if (ThreatEvaluator.NeedsAntiAir(c, lane, radius) && !TargetMaskUtil.Allows(mask, TargetKind.Air))
            {
                return PoorCounterFit;
            }
            return TargetMaskUtil.Allows(mask, TargetKind.Ground) ? 1f : PoorCounterFit;   // Голем б'є лише споруди
        }

        /// <summary>Атака = attackWeakLaneWeight × (0,5 + 0,5 × (1 − HP башти/max)) × (спокійно ? 1 : 0,3).</summary>
        public static float Attack(AIProfile p, AIContext c, LaneId lane, float totalThreat)
        {
            float weakness = 1f - LaneAnalysis.EnemyTowerHpFraction(c, lane);
            float calm = totalThreat <= 0f ? 1f : CalmFactorWhenThreatened;
            return p.attackWeakLaneWeight * (AttackBase + (1f - AttackBase) * weakness) * calm;
        }

        /// <summary>Вогняна куля = spellClusterWeight × сумарна ціна кластера, лише якщо юнітів ≥ minClusterCountForSpell.</summary>
        public static float Fireball(AIProfile p, int count, float totalCost)
        {
            return count >= p.minClusterCountForSpell ? p.spellClusterWeight * totalCost : 0f;
        }

        /// <summary>Лікування = spellClusterWeight × ціна поранених у радіусі × 0,5.</summary>
        public static float Heal(AIProfile p, float hurtCost)
        {
            return p.spellClusterWeight * hurtCost * HealScale;
        }

        /// <summary>Чекати = saveForBigCardWeight, якщо в руці є карта з cost ≥ bigCardCost, на неї (з урахуванням minEnergyReserve) не вистачає і загроза мала; інакше 0.
        /// E6-B1: раніше рахували лише cost > energy — при 5 енергії Save вимикався, а атака Голема ще блокувалась резервом (5 − 5 &lt; 1), і ШІ витрачав енергію на дешевшу карту.</summary>
        public static float Save(AIProfile p, AIContext c, float maxThreat)
        {
            if (maxThreat >= SmallThreat)
            {
                return 0f;
            }
            for (int i = 0; i < c.Hand.Count; i++)
            {
                if (c.Hand[i].cost >= p.bigCardCost && c.Hand[i].cost + p.minEnergyReserve > c.Energy)
                {
                    return p.saveForBigCardWeight;
                }
            }
            return 0f;
        }

        public static float CostPenalty(CardData card)
        {
            return card.cost * CostPenaltyPerEnergy;
        }

        /// <summary>Множник атаки для облогових карт (маска цілей — лише Building, тобто Голем): 1 + siegeBonus; іншим — 1.
        /// Без нього Голем з найбільшим штрафом за ціну ніколи не вигравав у дешевших карт (E6-B1).</summary>
        public static float SiegeFactor(AIProfile p, CardData card)
        {
            bool siege = card.unit != null && card.unit.targets == TargetMask.Building;
            return siege ? 1f + p.siegeBonus : 1f;
        }

        /// <summary>Мінімум поранених для Лікування: profile.minHealCount, але не менше 1 (один приречений юніт — не привід, E6-B1).</summary>
        public static int MinHealCount(AIProfile p)
        {
            return Mathf.Max(1, p.minHealCount);
        }

        /// <summary>Оборона: посередині між точкою захисту дороги і найближчою загрозою, затиснуто в свою зону дороги.</summary>
        public static Vector2 DefencePoint(AIContext c, LaneId lane)
        {
            Vector2 defence = c.OwnDefencePoint(lane);
            Vector2 nearest = defence;
            float best = float.MaxValue;
            foreach (UnitSnapshot u in c.Enemies)
            {
                float d = Vector2.Distance(u.position, defence);
                if (d < best)
                {
                    best = d;
                    nearest = u.position;
                }
            }
            return ClampIntoZone(c, lane, (defence + nearest) * 0.5f);
        }

        /// <summary>Атака: на осі дороги, за 1,5 тайла від річки на своєму боці (біля мосту).</summary>
        public static Vector2 AttackPoint(AIContext c, LaneId lane)
        {
            float riverEdge = Mathf.Max(Mathf.Abs(c.Config.riverMinY), Mathf.Abs(c.Config.riverMaxY));
            float y = -TeamUtil.ForwardY(c.Team) * (riverEdge + BridgeOffset);
            return ClampIntoZone(c, lane, new Vector2(c.LaneX(lane), y));
        }

        /// <summary>Затискає точку в прямокутник зони розміщення своєї команди на дорозі (з відступом 0,1).</summary>
        public static Vector2 ClampIntoZone(AIContext c, LaneId lane, Vector2 point)
        {
            Rect zone = DeployRules.ZoneFor(c.Config, c.Team, lane);
            return new Vector2(Mathf.Clamp(point.x, zone.xMin + ZoneInset, zone.xMax - ZoneInset), Mathf.Clamp(point.y, zone.yMin + ZoneInset, zone.yMax - ZoneInset));
        }
    }
}
