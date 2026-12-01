// ============================================================
// Клас: CardPlayService
// Відповідальність: єдиний шлях зіграти карту для обох сторін: перевіряє стан матчу → зону (Troop) чи межі арени (Spell) → списує енергію →
//   крутить колоду → спавнить юнітів або застосовує заклинання → кидає CardPlayed. Звичайний клас без Unity-об'єктів.
// Хто викликає / від чого залежить: PlayerInputController (клік гравця) і AIController (E3) → TryPlay; залежить від GameManager.State, ArenaContext
//   (Config, Factory, Spells), DeployRules, PlayerSide (Energy, Deck). CardPlayServiceTests.
// Ключові правила GDD: §5 — без енергії карту не зіграти; §Р4 — військо лише в зонах своєї половини, заклинання будь-де в арені.
// ============================================================
using System;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Match
{
    public class CardPlayService
    {
        private readonly ArenaContext _ctx;
        private readonly GameManager _game;

        public CardPlayService(ArenaContext ctx, GameManager game)
        {
            _ctx = ctx;
            _game = game;
        }

        /// <summary>Пробує зіграти карту зі слота handIndex у точці point. При відмові нічого не змінює (ні енергії, ні колоди).</summary>
        public PlayResult TryPlay(PlayerSide side, int handIndex, Vector2 point)
        {
            if (handIndex < 0 || handIndex >= Deck.HandSize)
            {
                throw new ArgumentOutOfRangeException(nameof(handIndex));
            }
            if (_game.State != MatchState.Playing)
            {
                return PlayResult.MatchNotRunning;
            }
            CardData card = side.Deck.Hand[handIndex];
            LaneId lane = LaneId.Left;
            if (card.kind == CardKind.Troop)
            {
                if (!DeployRules.TryGetDeployLane(_ctx.Config, side.Team, point, out lane))
                {
                    return PlayResult.InvalidZone;
                }
            }
            else if (!DeployRules.IsInsideArena(_ctx.Config, point))
            {
                return PlayResult.InvalidZone;
            }
            if (!side.Energy.TrySpend(card.cost))
            {
                return PlayResult.NotEnoughEnergy;
            }
            side.Deck.Play(handIndex);
            if (card.kind == CardKind.Troop)
            {
                _ctx.Factory.SpawnCard(card, side.Team, lane, point);
            }
            else
            {
                _ctx.Spells.Cast(card.spell, side.Team, point);
            }
            GameEvents.RaiseCardPlayed(side.Team, card, point);
            return PlayResult.Ok;
        }
    }
}
