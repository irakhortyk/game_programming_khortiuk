// ============================================================
// Клас: BattleHudView
// Відповідальність: вузол HUD бою (E8-T3) — бокові панелі з таймером, рахунком і картами: показується на старті матчу, ховається, поки відкрите меню;
//   оновлює рахунок знищених башт (ScoreView) на кожне TowerDestroyed і рівень ШІ на MatchStarted; E8-T5 — банери «Бій!» (MatchStarted) і
//   «Остання хвилина — ×2 енергія» (FinalMinuteStarted). E8-T8 — разом із HUD ховає й смуги HP споруд у світі. Нічого не рахує — бере GameManager.Snapshot.
// Хто викликає / від чого залежить: HudBuilder → Setup(score); UIManager.Init → Init(game), UIManager.ShowStartPanel → SetVisible(false).
//   Слухає GameEvents.MatchStarted / TowerDestroyed, відписується в OnDestroy. MatchSettings.SelectedProfile — назва рівня.
// Ключові правила GDD: розділ UI — HUD ліворуч/праворуч на 16:9; §1 — рахунок башт вирішує нічию за часом.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class BattleHudView : MonoBehaviour
    {
        [SerializeField] private ScoreView _score;
        [SerializeField] private BannerView _fightBanner;     // E8-T5: «Бій!»; може бути null
        [SerializeField] private BannerView _finalBanner;     // E8-T5: «Остання хвилина — ×2 енергія»; може бути null
        [SerializeField] private GameObject _worldBars;       // E8-T8: вузол HpBars (смуги HP споруд у світі) — у меню сховані; може бути null

        [SerializeField] private PauseView _pause;            // рецензія v1.2: пауза й «Меню» в лівій панелі; може бути null

        private GameManager _game;

        public bool Visible => gameObject.activeSelf;

        public void Setup(ScoreView score)
        {
            _score = score;
        }

        public void SetupBanners(BannerView fight, BannerView finalMinute)
        {
            _fightBanner = fight;
            _finalBanner = finalMinute;
        }

        /// <summary>E8-T8: смуги HP споруд у світі ховаються разом із HUD бою (у меню цифри «3000/1500» конкурували з панеллю).</summary>
        public void SetupWorldBars(GameObject worldBars)
        {
            _worldBars = worldBars;
        }

        public void SetupPause(PauseView pause)
        {
            _pause = pause;
        }

        /// <summary>Підписки на події матчу; рахунок 0 : 0. onMenu — вихід у меню з бою (кнопка «Меню» лівої панелі).</summary>
        public void Init(GameManager game, System.Action onMenu = null)
        {
            _game = game;
            if (_pause != null && onMenu != null) _pause.Bind(onMenu);
            GameEvents.MatchStarted += OnMatchStarted;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.FinalMinuteStarted += OnFinalMinute;
            GameEvents.MatchEnded += OnMatchEnded;
            Refresh();
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (_worldBars != null) _worldBars.SetActive(visible);
        }

        private void OnDestroy()
        {
            GameEvents.MatchStarted -= OnMatchStarted;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.FinalMinuteStarted -= OnFinalMinute;
            GameEvents.MatchEnded -= OnMatchEnded;
        }

        // Рецензія 2: фортеця теж споруда — рахунок HUD має збігатися з екраном результату.
        private void OnMatchEnded(MatchOutcome outcome)
        {
            Refresh();
        }

        private void OnFinalMinute()
        {
            if (_finalBanner != null) _finalBanner.Play("Остання хвилина — ×2 енергія");
        }

        private void OnMatchStarted()
        {
            SetVisible(true);
            if (_fightBanner != null) _fightBanner.Play("Бій!");
            _score.ShowLevel(MatchSettings.SelectedProfile != null ? MatchSettings.SelectedProfile.displayName : "");
            Refresh();
        }

        private void OnTowerDestroyed(Tower tower)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (_game != null)
            {
                SideSnapshot player = _game.Snapshot(Team.Player), enemy = _game.Snapshot(Team.Enemy);
                _score.Show(EndScreenView.StructuresDestroyed(player, enemy), EndScreenView.StructuresDestroyed(enemy, player));
            }
        }
    }
}
