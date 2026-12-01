// ============================================================
// Клас: PauseView
// Відповідальність: пауза матчу й вихід у меню з бою (рецензія v1.2, P1-3): кнопка «Пауза» / «Грати» зупиняє час гри (Time.timeScale 0 — BattleLoop
//   отримує dt = 0, анімації й частинки стоять) і показує затемнення з написом «Пауза», яке перекриває кліки по полю; кнопка «Меню» знімає паузу
//   й викликає onMenu (UIManager.Menu) лише після другого кліку: перший змінює напис на «Вийти?» на ConfirmSeconds (захист від випадкового виходу).
//   Логіки бою не знає. При знищенні (перезавантаження сцени) час повертається до 1.
// Хто викликає / від чого залежить: HudBuilder → Setup(кнопки, напис, затемнення); BattleHudView.Init → Bind(onMenu). UnityEngine.UI, TMP.
// Ключові правила GDD: §16 — гравець керує матчем без розробника (новий матч, вихід у меню).
// ============================================================
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class PauseView : MonoBehaviour
    {
        private const string PauseLabel = "Пауза", ResumeLabel = "Грати";   // рецензія 2: «Далі» дублювало заголовок наступної картки
        private const string MenuLabel = "Меню", ConfirmLabel = "Вийти?";
        private const float ConfirmSeconds = 3f;          // скільки чекати другий клік по «Меню»

        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private TMP_Text _pauseText;     // напис на кнопці паузи
        [SerializeField] private TMP_Text _menuText;      // напис на кнопці меню («Меню» / «Вийти?»)
        [SerializeField] private Sprite _menuSprite;      // звичайний вигляд кнопки «Меню»; може бути null
        [SerializeField] private Sprite _confirmSprite;   // вигляд на час запиту «Вийти?» (акцентна кнопка); може бути null
        [SerializeField] private GameObject _overlay;     // затемнення поля з написом «Пауза»; перекриває кліки по арені

        private float _confirmLeft;   // > 0 — чекаємо другий клік по «Меню»

        public bool Paused { get; private set; }
        public bool Confirming => _confirmLeft > 0f;
        public Button PauseButton => _pauseButton;
        public Button MenuButton => _menuButton;

        /// <summary>Editor (HudBuilder): посилання; затемнення сховане.</summary>
        public void Setup(Button pauseButton, Button menuButton, TMP_Text pauseText, TMP_Text menuText, GameObject overlay)
        {
            _pauseButton = pauseButton;
            _menuButton = menuButton;
            _pauseText = pauseText;
            _menuText = menuText;
            _overlay = overlay;
            _overlay.SetActive(false);
        }

        /// <summary>Editor (HudBuilder): спрайти кнопки «Меню» — звичайний і на час запиту «Вийти?».</summary>
        public void SetupConfirm(Sprite menuSprite, Sprite confirmSprite)
        {
            _menuSprite = menuSprite;
            _confirmSprite = confirmSprite;
        }

        /// <summary>Підписує кнопки. onMenu — вихід у меню (пауза перед ним знімається, щоб перехід не завис).</summary>
        public void Bind(Action onMenu)
        {
            _pauseButton.onClick.AddListener(() => SetPaused(!Paused));
            _menuButton.onClick.AddListener(() =>
            {
                if (!Confirming)
                {
                    SetConfirm(ConfirmSeconds);   // перший клік — лише запит
                    return;
                }
                SetConfirm(0f);
                SetPaused(false);
                onMenu();
            });
        }

        /// <summary>Зупиняє або відновлює час гри й оновлює напис кнопки.</summary>
        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            _pauseText.text = paused ? ResumeLabel : PauseLabel;
            _overlay.SetActive(paused);
        }

        // Запит «Вийти?» гасне сам; час unscaled — працює й на паузі.
        private void LateUpdate()
        {
            if (Confirming) SetConfirm(_confirmLeft - Time.unscaledDeltaTime);
        }

        private void SetConfirm(float seconds)
        {
            _confirmLeft = Mathf.Max(0f, seconds);
            _menuText.text = Confirming ? ConfirmLabel : MenuLabel;
            if (_confirmSprite != null) _menuButton.image.sprite = Confirming ? _confirmSprite : _menuSprite;
        }

        private void OnDestroy()
        {
            if (Paused) Time.timeScale = 1f;   // сцена перезавантажується — наступний матч не має стартувати на паузі
        }
    }
}
