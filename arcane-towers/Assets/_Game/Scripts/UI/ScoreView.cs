// ============================================================
// Клас: ScoreView
// Відповідальність: ліва панель HUD (E8-T3): рахунок знищених башт «Ви N» (синя стрічка) і «ШІ N» (червона) та назва рівня ШІ. Лише показ.
// Хто викликає / від чого залежить: HudBuilder → Setup; UIManager → Show(player, enemy) на TowerDestroyed і старті матчу, ShowLevel(name) на MatchStarted.
//   Числа бере UIManager з GameManager.Snapshot(team).towersDestroyedByThisSide.
// Ключові правила GDD: §1 — при рівному часі перемагає той, хто знищив більше башт.
// ============================================================
using TMPro;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class ScoreView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _player;
        [SerializeField] private TMP_Text _enemy;
        [SerializeField] private TMP_Text _level;

        /// <summary>Поточні написи (тести, eval).</summary>
        public string PlayerText => _player.text;
        public string EnemyText => _enemy.text;
        public string LevelText => _level.text;

        public void Setup(TMP_Text player, TMP_Text enemy, TMP_Text level)
        {
            _player = player;
            _enemy = enemy;
            _level = level;
        }

        public void Show(int playerTowers, int enemyTowers)
        {
            _player.text = "Ви  " + playerTowers;
            _enemy.text = "ШІ  " + enemyTowers;
        }

        public void ShowLevel(string levelName)
        {
            _level.text = string.IsNullOrEmpty(levelName) ? "" : "Рівень: " + levelName;
        }
    }
}
