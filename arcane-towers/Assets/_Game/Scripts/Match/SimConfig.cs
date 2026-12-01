// ============================================================
// Клас: SimConfig
// Відповідальність: вхід headless-симуляції одного матчу ШІ проти ШІ: колоди й профілі обох сторін (A = Player, B = Enemy), правила, арена,
//   дані башти/фортеці, seed (детермінізм) і крок dt. Лише дані.
// Хто викликає / від чого залежить: SimulationTests та звіт балансу (E6-T2) збирають з асетів Data/; BattleSimulator.Run читає.
// Ключові правила GDD: §Р3 — уся логіка через Init/Tick, тому матч можна прокрутити без Play; §8 — ШІ грає за тими самими правилами.
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;

namespace ArcaneTowers.Match
{
    public class SimConfig
    {
        public DeckData deckA;          // сторона A = Team.Player (грає ШІ)
        public DeckData deckB;          // сторона B = Team.Enemy
        public AIProfile profileA;
        public AIProfile profileB;
        public MatchRulesData rules;
        public ArenaConfig arena;
        public TowerData tower;
        public TowerData fortress;
        public int seed = 1;
        public float dt = 0.05f;        // крок симуляції, с (20 кроків на секунду матчу)
    }
}
