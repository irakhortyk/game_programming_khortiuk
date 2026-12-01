// ============================================================
// Клас: ScreenFader
// Відповідальність: перехід між екранами (E8-T5): повноекранне затемнення кольором чорнила за fadeTime (unscaled). Сцена стартує темною
//   (альфа 1, задано білдером) і висвітлюється сама; FadeThrough(action) — затемнити → виконати action (перезавантажити сцену або стартувати
//   матч) → висвітлити. Поки екран темний, кліки блокуються; повторний виклик під час переходу ігнорується. Лише вигляд.
// Хто викликає / від чого залежить: HudBuilder/MomentsBuilder → Setup (останній елемент Canvas HUD); UIManager → FadeThrough на «Грати», «Ще раз», «Меню».
//   FeelSettings. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §10 — без різких перемикань екранів.
// ============================================================
using System;
using ArcaneTowers.Vfx;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private Image _image;
        [SerializeField] private FeelSettings _feel;

        private float _target;                 // 0 — прозоро, 1 — темно
        private Action _onDark;                // що виконати, коли екран повністю темний

        /// <summary>Поточна непрозорість (тести, eval).</summary>
        public float Alpha => _image.color.a;
        /// <summary>Триває перехід (затемнення з дією або висвітлення).</summary>
        public bool Busy => _onDark != null || Alpha > 0.001f;

        /// <summary>Editor: зображення на весь екран; стартова альфа 1 — нова сцена з'являється з темряви.</summary>
        public void Setup(Image image, FeelSettings feel)
        {
            _image = image;
            _feel = feel;
            Color c = GamePalette.Ink;
            c.a = 1f;
            _image.color = c;
            _image.raycastTarget = true;
        }

        /// <summary>Затемнити, виконати action, висвітлити. Без FeelSettings (тести) — action одразу.</summary>
        public void FadeThrough(Action action)
        {
            if (_feel == null)
            {
                action();
                return;
            }
            if (_onDark != null)
            {
                return;                        // перехід уже йде — подвійний клік не запускає другий
            }
            _onDark = action;
            _target = 1f;
        }

        private void LateUpdate()
        {
            if (_feel == null)
            {
                return;
            }
            Color c = _image.color;
            c.a = Mathf.MoveTowards(c.a, _target, Time.unscaledDeltaTime / _feel.fadeTime);
            _image.color = c;
            _image.raycastTarget = c.a > 0.01f;
            if (_onDark != null && c.a >= 1f)
            {
                Action action = _onDark;
                _onDark = null;
                _target = 0f;
                action();                      // після LoadScene цей об'єкт знищиться — нова сцена висвітлиться сама
            }
        }
    }
}
