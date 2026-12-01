// ============================================================
// Клас: Stage2Match
// Відповідальність: інтеграційні сценарії етапу 2 у Play: ScriptedPush — кожні 4 с ігрового часу грає першу доступну карту гравця на лівій дорозі через
//   CardPlayService (імітація гравця), поки в лівої башти ворога > 500 HP (далі її добивають викликані юніти, а фортеця має встояти до кінця часу); Idle — нічого не грає (сценарій Draw). Обидва ставлять Time.timeScale = 8.
// Хто викликає / від чого залежить: агент: Play → `unity command script run --file AgentScripts/Stage2Match.cs --entry ArcaneTowers.AgentScripts.Stage2Match.ScriptedPush`
//   (або `.Idle`, `.Stop`). Крокує через EditorApplication.update; FindAnyObjectByType дозволено (агент-скрипт).
// Ключові правила GDD: §1 — після 4 хв перемагає той, хто знищив більше башт.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class Stage2Match
    {
        private const float IntervalSeconds = 4f;          // ігрового часу між картами
        private const float TimeScale = 8f;
        private const float StopAtTowerHp = 500f;        // далі башту добивають уже викликані юніти, а фортеця має встояти до кінця часу
        private static readonly Vector2 DeployPoint = new Vector2(-5.5f, -8f);
        private static readonly Vector2 HealPoint = new Vector2(-5.5f, 2f);

        private static ArenaInstaller _installer;
        private static float _nextPlayAt;
        private static int _played;

        /// <summary>Імітація гравця: карти ліворуч кожні 4 с, поки в лівої башти ворога > 500 HP; далі чекає кінця часу.</summary>
        public static void ScriptedPush()
        {
            if (!Prepare())
            {
                return;
            }
            EditorApplication.update += Step;
            Debug.Log("Stage2Match.ScriptedPush: старт, timeScale=" + TimeScale);
        }

        /// <summary>Нічого не грає — лише прискорює час (очікуваний результат Draw).</summary>
        public static void Idle()
        {
            if (Prepare())
            {
                Debug.Log("Stage2Match.Idle: старт, timeScale=" + TimeScale);
            }
        }

        public static void Stop()
        {
            EditorApplication.update -= Step;
            Time.timeScale = 1f;
        }

        private static bool Prepare()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("Stage2Match: спершу запусти Play.");
                return false;
            }
            EditorApplication.update -= Step;
            _installer = Object.FindAnyObjectByType<ArenaInstaller>();
            _nextPlayAt = 0f;
            _played = 0;
            Time.timeScale = TimeScale;
            return true;
        }

        private static void Step()
        {
            if (!Application.isPlaying || _installer == null)
            {
                Stop();
                return;
            }
            GameManager game = _installer.Game;
            if (game.State != MatchState.Playing)
            {
                Debug.Log("Stage2Match: матч " + game.State + " outcome=" + game.Outcome + " played=" + _played + " elapsed=" + game.Elapsed.ToString("F1"));
                Stop();
                return;
            }
            if (_installer.Context.GetTower(Team.Enemy, LaneId.Left).Health.Current <= StopAtTowerHp || game.Elapsed < _nextPlayAt)
            {
                return;
            }
            PlayerSide side = game.Player;
            for (int i = 0; i < Deck.HandSize; i++)
            {
                CardData card = side.Deck.Hand[i];
                if (!side.Energy.CanAfford(card.cost))
                {
                    continue;
                }
                PlayResult result = _installer.CardPlay.TryPlay(side, i, PointFor(card));
                Debug.Log("Stage2Match: t=" + game.Elapsed.ToString("F1") + " " + card.cardId + " → " + result);
                if (result == PlayResult.Ok)
                {
                    _played++;
                    _nextPlayAt = game.Elapsed + IntervalSeconds;
                }
                return;
            }
        }

        // Військо — у ліву зону; Вогняна куля — по лівій башті ворога; Лікування — на міст, де б'ються свої.
        private static Vector2 PointFor(CardData card)
        {
            if (card.kind == CardKind.Troop)
            {
                return DeployPoint;
            }
            return card.spell.effect == SpellEffect.Damage ? _installer.Context.GetTower(Team.Enemy, LaneId.Left).Position : HealPoint;
        }
    }
}
