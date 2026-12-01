// ============================================================
// Клас: MatchRules
// Відповідальність: чиста статична функція умов завершення матчу: за фортецями (одразу), а коли час вийшов — за баштами, потім за HP, інакше нічия.
// Хто викликає / від чого залежить: GameManager.Tick щокадру передає зрізи обох сторін і прапорець timeUp. Без Unity-об'єктів. MatchRulesTests.
// Ключові правила GDD: §1 — знищення фортеці завершує матч одразу; після 4 хв перемагає той, хто знищив більше ворожих башт;
//   за рівності — у кого більше сумарне HP споруд; інакше нічия. Обидві фортеці в одному тіку → нічия.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Match
{
    public static class MatchRules
    {
        /// <summary>Повертає результат матчу або None, якщо матч триває.</summary>
        public static MatchOutcome Evaluate(SideSnapshot player, SideSnapshot enemy, bool timeUp)
        {
            if (!player.fortressAlive && !enemy.fortressAlive)
            {
                return MatchOutcome.Draw;
            }
            if (!player.fortressAlive)
            {
                return MatchOutcome.EnemyWin;
            }
            if (!enemy.fortressAlive)
            {
                return MatchOutcome.PlayerWin;
            }
            if (!timeUp)
            {
                return MatchOutcome.None;
            }
            if (player.towersDestroyedByThisSide != enemy.towersDestroyedByThisSide)
            {
                return player.towersDestroyedByThisSide > enemy.towersDestroyedByThisSide ? MatchOutcome.PlayerWin : MatchOutcome.EnemyWin;
            }
            // HP — float: майже рівні значення вважаємо рівними, щоб нічия не залежала від похибки округлення.
            if (!Mathf.Approximately(player.totalStructureHp, enemy.totalStructureHp))
            {
                return player.totalStructureHp > enemy.totalStructureHp ? MatchOutcome.PlayerWin : MatchOutcome.EnemyWin;
            }
            return MatchOutcome.Draw;
        }
    }
}
