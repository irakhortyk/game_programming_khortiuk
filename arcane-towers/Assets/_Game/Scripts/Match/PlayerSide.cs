// ============================================================
// Клас: PlayerSide
// Відповідальність: усе, що належить одній стороні матчу: команда, запас енергії та колода. Лише зв'язка даних — без логіки.
// Хто викликає / від чого залежить: GameManager.Init створює для Player і Enemy (енергію тикає GameManager); CardPlayService читає Energy/Deck;
//   PlayerInputController і HUD — сторона гравця; AIController — сторона ворога.
// Ключові правила GDD: §5 — кожна сторона має власну енергію (max 10) і колоду 6/4/2.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;

namespace ArcaneTowers.Match
{
    public class PlayerSide
    {
        public Team Team { get; }
        public EnergyBank Energy { get; }
        public Deck Deck { get; }

        public PlayerSide(Team team, EnergyBank energy, Deck deck)
        {
            Team = team;
            Energy = energy;
            Deck = deck;
        }
    }
}
