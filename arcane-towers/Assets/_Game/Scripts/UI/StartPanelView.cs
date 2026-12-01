// ============================================================
// Клас: StartPanelView
// Відповідальність: стартове меню (оверлей): назва гри, кнопки рівнів «Легко / Нормально / Складно» з підсвіткою вибраного, кнопка «Грати». Лише візуал.
//   E8-T8: рівні — перемикач: вибраний яскравий із золотою рамкою, решта приглушені (FeelSettings.menuUnselectedTint).
// Хто викликає / від чого залежить: UIManager → Bind(onLevel, onPlay), SetSelected, Show/Hide; StartPanelBuilder → Setup(...).
// Ключові правила GDD: рівні складності ШІ; старт матчу з меню без втручання розробника.
// ============================================================
using System;
using ArcaneTowers.Vfx;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class StartPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _levelButtons;   // порядок = AIProfile[] з ArenaInstaller (Easy, Normal, Hard)
        [SerializeField] private Image[] _highlights;      // рамка вибраного рівня
        [SerializeField] private Button _play;
        [SerializeField] private Button _cardsButton;      // «Карти» — відкриває сторінку карт; може бути null
        [SerializeField] private CardsPanelView _cardsPanel; // сторінка карт; може бути null
        [SerializeField] private FeelSettings _feel;      // E8-T5: «дихання» вибраного рівня; null — без анімації

        public bool IsShown => _root.activeSelf;
        public Button PlayButton => _play;
        public Button CardsButton => _cardsButton;
        public CardsPanelView CardsPanel => _cardsPanel;
        public int Selected { get; private set; }

        public Button LevelButton(int index)
        {
            return _levelButtons[index];
        }

        public void Setup(GameObject root, Button[] levelButtons, Image[] highlights, Button play)
        {
            _root = root;
            _levelButtons = levelButtons;
            _highlights = highlights;
            _play = play;
            Hide();
        }

        /// <summary>Editor (HudBuilder): кнопка «Карти» і сторінка, яку вона відкриває.</summary>
        public void SetupCards(Button cardsButton, CardsPanelView cardsPanel)
        {
            _cardsButton = cardsButton;
            _cardsPanel = cardsPanel;
        }

        /// <summary>Підписує кнопки (у рантаймі). onLevel отримує індекс рівня.</summary>
        public void Bind(Action<int> onLevel, Action onPlay)
        {
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                int index = i;                                // копія для замикання
                _levelButtons[i].onClick.AddListener(() => onLevel(index));
            }
            _play.onClick.AddListener(() => onPlay());
            if (_cardsButton != null && _cardsPanel != null)
            {
                _cardsButton.onClick.AddListener(_cardsPanel.Show);
                _cardsPanel.Bind();
            }
        }

        public void SetSelected(int index)
        {
            Selected = index;
            for (int i = 0; i < _highlights.Length; i++)
            {
                _highlights[i].enabled = i == index;
                float t = i == index || _feel == null ? 1f : _feel.menuUnselectedTint;
                _levelButtons[i].image.color = new Color(t, t, t, 1f);
            }
        }

        public void SetupFeel(FeelSettings feel)
        {
            _feel = feel;
        }

        // E8-T5: вибрана кнопка рівня м'яко «дихає», решта — масштаб 1. Час unscaled (меню може бути відкрите при будь-якому timeScale).
        private void LateUpdate()
        {
            if (_feel == null || !IsShown)
            {
                return;
            }
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                float s = i == Selected ? 1f + _feel.breathAmplitude * Mathf.Sin(Time.unscaledTime * _feel.breathSpeed) : 1f;
                _levelButtons[i].transform.localScale = new Vector3(s, s, 1f);
            }
        }

        public void Show()
        {
            _root.SetActive(true);
        }

        public void Hide()
        {
            _root.SetActive(false);
        }
    }
}
