// ============================================================
// Клас: RandomBrain
// Відповідальність: базовий ШІ з GDD: серед карт у руці з cost ≤ energy бере випадкову, дорогу — випадкову; військо ставить у (lane.x ± 1; своя половина, |y| = 10),
//   шкоду кидає в найближчого ворога до своєї башти цієї дороги, лікування — у свого юніта з найменшою часткою HP; без цілі — чекає. Детерміновано за seed.
// Хто викликає / від чого залежить: AIController.Tick → Decide(AIContext). System.Random(seed) з ArenaInstaller. RandomBrainTests.
// Ключові правила GDD: §8 «Базовий ШІ»: періодично перевіряє карти, бере доступну за енергією, вибирає дорогу, створює військо або застосовує заклинання.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public class RandomBrain : IAIBrain
    {
        private const float DeployDepth = 10f;      // |y| точки розміщення на своїй половині (зона y ∈ [2; 15] для ворога)
        private const float DeployJitter = 1f;      // ±1 від осі дороги (зона ±2,5)

        private readonly System.Random _rng;

        public RandomBrain(System.Random rng)
        {
            _rng = rng;
        }

        public AIAction Decide(AIContext c)
        {
            var affordable = new List<int>();
            for (int i = 0; i < c.Hand.Count; i++)
            {
                if (c.Hand[i].cost <= c.Energy)
                {
                    affordable.Add(i);
                }
            }
            if (affordable.Count == 0)
            {
                return AIAction.Wait("нема енергії");
            }
            int index = affordable[_rng.Next(affordable.Count)];
            CardData card = c.Hand[index];
            LaneId lane = _rng.Next(2) == 0 ? LaneId.Left : LaneId.Right;
            if (card.kind == CardKind.Troop)
            {
                return AIAction.Play(index, TroopPoint(c, lane), 0f, card.cardId + " на " + lane);
            }
            return SpellAction(c, card, index, lane);
        }

        private Vector2 TroopPoint(AIContext c, LaneId lane)
        {
            float x = c.LaneX(lane) + (_rng.Next(2) == 0 ? -DeployJitter : DeployJitter);
            float y = -TeamUtil.ForwardY(c.Team) * DeployDepth;     // своя половина: протилежно напрямку руху
            return new Vector2(x, y);
        }

        private static AIAction SpellAction(AIContext c, CardData card, int index, LaneId lane)
        {
            bool found = card.spell.effect == SpellEffect.Damage
                ? Nearest(c.Enemies, c.OwnDefencePoint(lane), out Vector2 point)
                : MostHurt(c.Own, out point);
            return found ? AIAction.Play(index, point, 0f, card.cardId + " у " + point) : AIAction.Wait("нема цілі для " + card.cardId);
        }

        private static bool Nearest(List<UnitSnapshot> units, Vector2 to, out Vector2 point)
        {
            point = Vector2.zero;
            float best = float.MaxValue;
            foreach (UnitSnapshot u in units)
            {
                float d = Vector2.Distance(u.position, to);
                if (d < best)
                {
                    best = d;
                    point = u.position;
                }
            }
            return best < float.MaxValue;
        }

        private static bool MostHurt(List<UnitSnapshot> units, out Vector2 point)
        {
            point = Vector2.zero;
            float best = 1f;                                        // лише поранені (частка < 1)
            foreach (UnitSnapshot u in units)
            {
                if (u.HpFraction < best)
                {
                    best = u.HpFraction;
                    point = u.position;
                }
            }
            return best < 1f;
        }
    }
}
