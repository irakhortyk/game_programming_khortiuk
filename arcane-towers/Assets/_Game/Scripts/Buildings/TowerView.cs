// ============================================================
// Клас: TowerView
// Відповідальність: вигляд споруди: тримає SpriteRenderer дочірнього «View» і два спрайти (ціла / руїни); за Health.Died міняє спрайт на руїни (E8-T9: ×1,4)
//   і «трясе» картинку 0,3 с (синусоїда, що згасає). Логіки не має і на неї не впливає.
// Хто викликає / від чого залежить: ArenaBootstrapper.Structure → Setup (Editor); ArenaInstaller.InitSide → Bind(tower) після Tower.Init (Health уже є).
//   Слухає Tower.Health.Died. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §Р9 — pivot споруд знизу (у спрайті), шар Buildings; §3 — зруйнована башта лишається на арені як руїни.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.Buildings
{
    public class TowerView : MonoBehaviour
    {
        private const float ShakeDuration = 0.3f;    // с
        private const float ShakeAmplitude = 0.12f;  // тайлів на початку трясіння
        private const float ShakeFrequency = 40f;    // рад/с

        [SerializeField] private SpriteRenderer _sprite;   // дочірній «View»
        [SerializeField] private Sprite _intact;
        private const float RuinsScale = 1.4f;         // руїни ×1,4 від масштабу цілої споруди (лише вигляд)
        [SerializeField] private Sprite _destroyed;

        private Tower _tower;
        private Vector3 _restPos;
        private float _shakeTimer;   // > 0 — трясіння триває

        /// <summary>Чи показано руїни (тести, eval).</summary>
        public bool IsDestroyedShown => _sprite != null && _sprite.sprite == _destroyed;

        /// <summary>Editor (ArenaBootstrapper): посилання на рендерер і спрайти.</summary>
        public void Setup(SpriteRenderer sprite, Sprite intact, Sprite destroyed)
        {
            _sprite = sprite;
            _intact = intact;
            _destroyed = destroyed;
        }

        /// <summary>Прив'язує до споруди після Tower.Init: ціла картинка, підписка на смерть.</summary>
        public void Bind(Tower tower)
        {
            Unbind();
            _tower = tower;
            _restPos = _sprite.transform.localPosition;
            _sprite.sprite = _intact;
            _shakeTimer = 0f;
            tower.Health.Died += OnDied;
            SpriteFeedback feedback = GetComponent<SpriteFeedback>();   // E8-T4: спалах на удар (руїни замість згасання)
            if (feedback != null)
            {
                feedback.Bind(tower.Health, false, false);
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_tower != null && _tower.Health != null)
            {
                _tower.Health.Died -= OnDied;
            }
            _tower = null;
        }

        private void OnDied(Health health)
        {
            _sprite.sprite = _destroyed;
            _sprite.transform.localScale *= RuinsScale;   // E8-T9: купа каміння в кадрі руїн дрібна — «чорна діра» на місці башти
            _shakeTimer = ShakeDuration;
        }

        // Трясіння по x: амплітуда лінійно згасає до нуля, потім картинка повертається на місце.
        private void LateUpdate()
        {
            if (_shakeTimer <= 0f)
            {
                return;
            }
            _shakeTimer -= Time.deltaTime;
            if (_shakeTimer <= 0f)
            {
                _sprite.transform.localPosition = _restPos;
                return;
            }
            float elapsed = ShakeDuration - _shakeTimer;
            float dx = Mathf.Sin(elapsed * ShakeFrequency) * ShakeAmplitude * (_shakeTimer / ShakeDuration);
            _sprite.transform.localPosition = _restPos + new Vector3(dx, 0f, 0f);
        }
    }
}
