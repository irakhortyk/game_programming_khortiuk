// ============================================================
// Клас: SpriteFeedback
// Відповідальність: відгук спрайта на життя цілі (E8-T4): короткий червоний спалах на кожну шкоду, поява юніта «стрибком» (масштаб 0 → 1, OutBack)
//   і плавне згасання після смерті. Лише колір і масштаб картинки; логіка й Health не змінюються.
// Хто викликає / від чого залежить: UnitPrefabBuilder / FeelBuilder (Editor) → Setup; UnitView.Bind / TowerView.Bind → Bind(health, popIn, fadeOnDeath).
//   Слухає Health.Damaged / Died, відписується в OnDestroy. Параметри — FeelSettings. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §10 — відгук на удар ≤ 100 мс.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    public class SpriteFeedback : MonoBehaviour
    {
        private const float OutBack = 1.70158f;          // стандартний перехлест easeOutBack

        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private FeelSettings _feel;

        private Health _health;
        private Color _baseColor;
        private Vector3 _baseScale;
        private float _flash;        // > 0 — спалах триває (с)
        private float _pop = -1f;    // ≥ 0 — минуло з початку появи (с); < 0 — появи нема
        private float _dead = -1f;   // ≥ 0 — минуло від смерті (с)
        private bool _fadeOnDeath;

        public void Setup(SpriteRenderer sprite, FeelSettings feel)
        {
            _sprite = sprite;
            _feel = feel;
        }

        /// <summary>Підписка на Health; popIn — анімація появи (юніти), fadeOnDeath — згасання після смерті (юніти; башти показують руїни).</summary>
        public void Bind(Health health, bool popIn, bool fadeOnDeath)
        {
            _health = health;
            _baseColor = _sprite.color;
            _baseScale = _sprite.transform.localScale;
            _fadeOnDeath = fadeOnDeath;
            _pop = popIn ? 0f : -1f;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }
        }

        private void OnDamaged(Health health, float amount)
        {
            _flash = _feel.flashDuration;
        }

        private void OnDied(Health health)
        {
            _flash = 0f;
            _dead = _fadeOnDeath ? 0f : -1f;
        }

        private void LateUpdate()
        {
            if (_feel == null || _health == null)
            {
                return;
            }
            float dt = Time.deltaTime;
            Color c = _baseColor;
            if (_flash > 0f)
            {
                _flash -= dt;
                c = Color.Lerp(_baseColor, _baseColor * _feel.flashColor, Mathf.Clamp01(_flash / _feel.flashDuration));
            }
            if (_dead >= 0f)
            {
                _dead += dt;
                c.a = _baseColor.a * (1f - Mathf.Clamp01((_dead - _feel.deathFadeDelay) / _feel.deathFadeDuration));
            }
            _sprite.color = c;
            if (_pop >= 0f)
            {
                _pop += dt;
                float t = Mathf.Clamp01(_pop / _feel.spawnPopDuration);
                _sprite.transform.localScale = _baseScale * EaseOutBack(t);
                if (t >= 1f) _pop = -1f;
            }
        }

        // easeOutBack: 0 → трохи більше 1 → 1 (стрибок появи).
        private static float EaseOutBack(float t)
        {
            float u = t - 1f;
            return 1f + (OutBack + 1f) * u * u * u + OutBack * u * u;
        }
    }
}
