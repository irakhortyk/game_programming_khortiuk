// ============================================================
// Клас: EndScreenView
// Відповідальність: екран результату як «момент» (E8-T5): затемнення наростає (поразка — темніше), панель з заголовком ПЕРЕМОГА / ПОРАЗКА / НІЧИЯ
//   з'являється з перехлестом, числа набігають від нуля, при перемозі — конфеті, кнопки «Ще раз» і «Меню» з'являються після endButtonsDelay.
//   E8-T8: під заголовком — причина результату (ReasonFor), статистика двома колонками «Ви | ШІ» (знищені башти, HP споруд), при перемозі —
//   три зірки по черзі (E8-T9: ResultStars — «корони» гравця, незароблені темні; лише при перемозі). Без SetupStats — старий рядок «Башти: a – b, HP: x – y»; без SetupMoments — панель 0,8 → 1 (E4-T8).
//   Нічого не рахує — текст із MatchOutcome і SideSnapshot.
// Хто викликає / від чого залежить: EndScreenBuilder → Setup, SetupMoments, SetupStats; UIManager → Bind(onRestart, onMenu), Show(outcome, player, enemy), Hide.
//   FeelSettings, ConfettiView, UiEase. LateUpdate — дозволений виняток для view-класів; час unscaled.
// Ключові правила GDD: §10 — екран Victory/Defeat/Draw; §16 — перезапуск без розробника; §1 — порядок правил: фортеця → башти → HP → нічия.
// ============================================================
using System;
using ArcaneTowers.Match;
using ArcaneTowers.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class EndScreenView : MonoBehaviour
    {
        private const float AppearDuration = 0.25f;      // запасна анімація без FeelSettings (E4-T8)
        private const float AppearStartScale = 0.8f;

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _details;      // рядок під заголовком: причина (E8-T8) або старий підсумок
        [SerializeField] private Button _restart;
        [SerializeField] private Button _menu;
        [SerializeField] private RectTransform _panel;   // анімована панель; null — без анімації
        [SerializeField] private Image _dim;             // E8-T5: затемнення; null — статичне
        [SerializeField] private RectTransform _buttons; // E8-T5: ряд кнопок, з'являється пізніше
        [SerializeField] private ConfettiView _confetti; // E8-T5: лише при перемозі
        [SerializeField] private FeelSettings _feel;
        [SerializeField] private TMP_Text[] _values;     // E8-T8: башти гравця, башти ШІ, HP гравця, HP ШІ; null — старий рядок
        [SerializeField] private RectTransform[] _stars; // E8-T8: зірки перемоги

        private float _age = -1f;                        // < 0 — анімації нема
        private float _dimTarget;
        private bool _win;
        private SideSnapshot _player;
        private SideSnapshot _enemy;

        public Button RestartButton => _restart;
        public Button MenuButton => _menu;
        public bool IsShown => _root.activeSelf;
        public string Title => _title.text;
        public string Details => _details.text;

        public void Setup(GameObject root, TMP_Text title, TMP_Text details, Button restart, Button menu, RectTransform panel = null)
        {
            _root = root;
            _title = title;
            _details = details;
            _restart = restart;
            _menu = menu;
            _panel = panel;
            Hide();
        }

        /// <summary>E8-T5: елементи «моменту» результату.</summary>
        public void SetupMoments(Image dim, RectTransform buttons, ConfettiView confetti, FeelSettings feel)
        {
            _dim = dim;
            _buttons = buttons;
            _confetti = confetti;
            _feel = feel;
        }

        /// <summary>E8-T8: чотири числа колонок «Ви | ШІ» (башти, башти, HP, HP) і зірки перемоги.</summary>
        public void SetupStats(TMP_Text[] values, RectTransform[] stars)
        {
            _values = values;
            _stars = stars;
        }

        /// <summary>Підписує «Ще раз» і «Меню» (у рантаймі, бо onClick не серіалізується).</summary>
        public void Bind(Action onRestart, Action onMenu)
        {
            _restart.onClick.AddListener(() => onRestart());
            _menu.onClick.AddListener(() => onMenu());
        }

        public static string TitleFor(MatchOutcome outcome)
        {
            switch (outcome)
            {
                case MatchOutcome.PlayerWin: return "ПЕРЕМОГА";
                case MatchOutcome.EnemyWin: return "ПОРАЗКА";
                case MatchOutcome.Draw: return "НІЧИЯ";
                default: return "";
            }
        }

        public static string DetailsFor(SideSnapshot player, SideSnapshot enemy)
        {
            return "Башти: " + player.towersDestroyedByThisSide + " – " + enemy.towersDestroyedByThisSide
                + ",  HP: " + Mathf.RoundToInt(player.totalStructureHp) + " – " + Mathf.RoundToInt(enemy.totalStructureHp);
        }

        /// <summary>E8-T8: чому матч закінчився так — у тому ж порядку, що MatchRules.Evaluate (фортеця → башти → HP → рівно).</summary>
        public static string ReasonFor(MatchOutcome outcome, SideSnapshot player, SideSnapshot enemy)
        {
            if (!player.fortressAlive && !enemy.fortressAlive) return "Обидві фортеці зруйновано";
            if (!enemy.fortressAlive) return "Ворожу фортецю зруйновано";
            if (!player.fortressAlive) return "Вашу фортецю зруйновано";
            if (outcome == MatchOutcome.Draw) return "Час вийшов: башти й HP рівні";
            if (player.towersDestroyedByThisSide != enemy.towersDestroyedByThisSide) return "Час вийшов: більше знищених башт";
            return "Час вийшов: більше HP споруд";
        }

        public void Show(MatchOutcome outcome, SideSnapshot player, SideSnapshot enemy)
        {
            _title.text = TitleFor(outcome);
            _title.color = outcome == MatchOutcome.PlayerWin ? GamePalette.Gold : outcome == MatchOutcome.EnemyWin ? GamePalette.Enemy : GamePalette.TextLight;   // рецензія v1.2: нічия нейтральна (бірюза = колір гравця)
            _details.text = _values == null ? DetailsFor(player, enemy) : ReasonFor(outcome, player, enemy);
            _player = player;
            _enemy = enemy;
            _win = outcome == MatchOutcome.PlayerWin;               // зірки — лише при перемозі (на поразці «зароблена» зірка плутала)
            ResultStars.Paint(_stars, ResultStars.Earned(player, enemy));
            ShowValues(1f);
            _root.SetActive(true);
            _age = 0f;
            _dimTarget = _feel == null ? 0f : (outcome == MatchOutcome.EnemyWin ? _feel.endDimLoss : _feel.endDimWin);
            if (_panel != null) _panel.localScale = Vector3.one * (_feel == null ? AppearStartScale : 0f);
            if (_buttons != null) _buttons.gameObject.SetActive(_feel == null);
            ResultStars.Animate(_stars, _win && _feel == null ? 1f : 0f, _feel);
            if (_confetti != null && outcome == MatchOutcome.PlayerWin) _confetti.Burst();
        }

        public void Hide()
        {
            _root.SetActive(false);
            _age = -1f;
        }

        private void LateUpdate()
        {
            if (_age < 0f || _panel == null)
            {
                return;
            }
            _age += Time.unscaledDeltaTime;
            if (_feel == null)
            {
                float k = Mathf.Clamp01(_age / AppearDuration);
                _panel.localScale = Vector3.one * Mathf.Lerp(AppearStartScale, 1f, k);
                if (k >= 1f) _age = -1f;
                return;
            }
            if (_dim != null)
            {
                Color c = _dim.color;
                c.a = _dimTarget * UiEase.OutCubic(_age / _feel.endDimTime);
                _dim.color = c;
            }
            _panel.localScale = Vector3.one * UiEase.OutBack(_age / _feel.endPanelIn);
            ShowValues(UiEase.OutCubic(_age / _feel.endCountUp));
            if (_win) ResultStars.Animate(_stars, _age - _feel.endPanelIn, _feel);
            if (_buttons != null && _age >= _feel.endButtonsDelay && !_buttons.gameObject.activeSelf)
            {
                _buttons.gameObject.SetActive(true);
            }
            float starsEnd = ResultStars.EndTime(_stars, _feel);
            if (_age >= Mathf.Max(Mathf.Max(_feel.endCountUp, _feel.endButtonsDelay), Mathf.Max(starsEnd, _feel.endDimTime)))
            {
                ShowValues(1f);                                  // точні фінальні числа
                if (_win) ResultStars.Animate(_stars, starsEnd, _feel);
                _age = -1f;
            }
        }

        // Числа «набігають»: k — частка від фінальних (лише для показу).
        private void ShowValues(float k)
        {
            if (_values == null)
            {
                if (_age >= 0f) _details.text = DetailsFor(Scaled(_player, k), Scaled(_enemy, k));
                return;
            }
            _values[0].text = Mathf.RoundToInt(StructuresDestroyed(_player, _enemy) * k).ToString();
            _values[1].text = Mathf.RoundToInt(StructuresDestroyed(_enemy, _player) * k).ToString();
            _values[2].text = Mathf.RoundToInt(_player.totalStructureHp * k).ToString();
            _values[3].text = Mathf.RoundToInt(_enemy.totalStructureHp * k).ToString();
        }

        /// <summary>Рецензія v1.2: рядок «Знищено споруд» = бічні башти + фортеця суперника (була «перемога 0 : 0»). Лише показ; правила рахують башти.</summary>
        public static int StructuresDestroyed(SideSnapshot side, SideSnapshot other) => side.towersDestroyedByThisSide + (other.fortressAlive ? 0 : 1);

        // Знімок для «набігання» старого рядка (без SetupStats).
        private static SideSnapshot Scaled(SideSnapshot s, float k)
        {
            s.towersDestroyedByThisSide = Mathf.RoundToInt(s.towersDestroyedByThisSide * k);
            s.totalStructureHp *= k;
            return s;
        }
    }
}
