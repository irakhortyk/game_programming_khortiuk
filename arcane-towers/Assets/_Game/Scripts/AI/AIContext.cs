// ============================================================
// Клас: AIContext
// Відповідальність: знімок ситуації для ШІ однієї сторони: енергія, рука, час, списки своїх і ворожих юнітів (UnitSnapshot), HP (поточне й максимум) і позиції всіх споруд,
//   конфіг арени. Збирається раз на рішення з UnitRegistry + ArenaContext; мозок читає лише його. Звичайний клас, у тестах заповнюється вручну.
// Хто викликає / від чого залежить: AIController → Build(self, opponent, arena, game); IAIBrain.Decide, ThreatEvaluator, LaneAnalysis, ClusterFinder читають.
//   Залежить від UnitRegistry, Unit, Tower, PlayerSide, Deck.Cards (ціни юнітів), GameManager (час).
// Ключові правила GDD: §8 — ШІ дивиться на доступні карти, енергію, дороги; §Р5 — «своє/вороже» за Team.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public class AIContext
    {
        private static readonly LaneId[] Lanes = { LaneId.Left, LaneId.Right };

        public Team Team;
        public float Energy;
        public IReadOnlyList<CardData> Hand;
        public float Elapsed;
        public float TimeLeft;
        public ArenaConfig Config;
        public List<UnitSnapshot> Own = new List<UnitSnapshot>();
        public List<UnitSnapshot> Enemies = new List<UnitSnapshot>();
        public float[] OwnTowerHp = new float[2];        // індекс = LaneId; мертва башта = 0
        public float[] EnemyTowerHp = new float[2];
        public float[] OwnTowerMaxHp = new float[2];
        public float[] EnemyTowerMaxHp = new float[2];
        public Vector2[] OwnTowerPos = new Vector2[2];
        public Vector2[] EnemyTowerPos = new Vector2[2];
        public float OwnFortressHp;
        public float EnemyFortressHp;
        public Vector2 OwnFortressPos;
        public Vector2 EnemyFortressPos;

        /// <summary>Що захищає ця дорога: своя башта, а якщо її вже нема — своя фортеця.</summary>
        public Vector2 OwnDefencePoint(LaneId lane)
        {
            return OwnTowerHp[(int)lane] > 0f ? OwnTowerPos[(int)lane] : OwnFortressPos;
        }

        /// <summary>x осі дороги з конфігу арени.</summary>
        public float LaneX(LaneId lane)
        {
            return lane == LaneId.Left ? Config.leftLaneX : Config.rightLaneX;
        }

        /// <summary>Збирає знімок для сторони self. Споруди в реєстрі пропускаються (вони читаються з ArenaContext).</summary>
        public static AIContext Build(PlayerSide self, PlayerSide opponent, ArenaContext arena, GameManager game)
        {
            var c = new AIContext
            {
                Team = self.Team,
                Energy = self.Energy.Current,
                Hand = self.Deck.Hand,
                Elapsed = game.Elapsed,
                TimeLeft = game.TimeLeft,
                Config = arena.Config
            };
            Dictionary<UnitData, int> costs = CostLookup(self.Deck.Cards, opponent.Deck.Cards);
            foreach (ITargetable t in UnitRegistry.All)
            {
                var unit = t as Unit;
                if (unit == null || !unit.IsAlive)
                {
                    continue;
                }
                (unit.Team == self.Team ? c.Own : c.Enemies).Add(UnitSnapshot.From(unit, costs));
            }
            Team enemy = TeamUtil.Opposite(self.Team);
            foreach (LaneId lane in Lanes)
            {
                Tower own = arena.GetTower(self.Team, lane);
                Tower theirs = arena.GetTower(enemy, lane);
                c.OwnTowerHp[(int)lane] = own.Health.Current;
                c.OwnTowerPos[(int)lane] = own.Position;
                c.EnemyTowerHp[(int)lane] = theirs.Health.Current;
                c.EnemyTowerPos[(int)lane] = theirs.Position;
                c.OwnTowerMaxHp[(int)lane] = own.Health.Max;
                c.EnemyTowerMaxHp[(int)lane] = theirs.Health.Max;
            }
            c.OwnFortressHp = arena.GetFortress(self.Team).Health.Current;
            c.OwnFortressPos = arena.GetFortress(self.Team).Position;
            c.EnemyFortressHp = arena.GetFortress(enemy).Health.Current;
            c.EnemyFortressPos = arena.GetFortress(enemy).Position;
            return c;
        }

        // Ціна юніта = ціна карти, що його спавнить (з обох колод); так ШІ оцінює «вартість» загрози.
        private static Dictionary<UnitData, int> CostLookup(IReadOnlyList<CardData> deckA, IReadOnlyList<CardData> deckB)
        {
            var costs = new Dictionary<UnitData, int>();
            AddCosts(costs, deckA);
            AddCosts(costs, deckB);
            return costs;
        }

        private static void AddCosts(Dictionary<UnitData, int> costs, IReadOnlyList<CardData> cards)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].unit != null)
                {
                    costs[cards[i].unit] = cards[i].cost;
                }
            }
        }
    }
}
