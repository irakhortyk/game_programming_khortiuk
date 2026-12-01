// ============================================================
// Клас: CameraShake
// Відповідальність: трясіння камери (E8-T4): слабке — вибух фаєрбола (SpellResolved з ефектом Damage), сильне — руйнування башти, найсильніше —
//   фортеці (TowerDestroyed). Зсув — шум Перліна (без UnityEngine.Random), згасає до нуля, камера повертається в базову позицію. Лише вигляд:
//   логіка й ввід камерою не користуються для правил (точка кліку зсувається на частку тайла лише під час трясіння).
// Хто викликає / від чого залежить: FeelBuilder (Editor) → Setup(feel) на Main Camera; ArenaInstaller.Start → Init() після GameEvents.ClearAll.
//   Відписується в OnDestroy. LateUpdate — дозволений виняток для view-класів; час — unscaled.
// Ключові правила GDD: §10 — відгук на руйнування; камера size 16,5, центр (0; 0) (§Р4) — після трясіння незмінні.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private FeelSettings _feel;

        private Vector3 _base;
        private float _amplitude;    // поточна сила (тайлів)
        private float _duration;     // повна тривалість поточного трясіння
        private float _left;         // скільки ще трясти (с)
        private bool _ready;

        /// <summary>Чи камера зараз зсунута (тести, eval).</summary>
        public bool Shaking => _left > 0f;

        public void Setup(FeelSettings feel)
        {
            _feel = feel;
        }

        /// <summary>Базова позиція й підписки. Викликати після GameEvents.ClearAll.</summary>
        public void Init()
        {
            _base = transform.position;
            _ready = true;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.SpellResolved += OnSpellResolved;
        }

        /// <summary>Почати трясіння; сильніше перекриває слабше, слабше не обриває сильне.</summary>
        public void Shake(float amplitude, float duration)
        {
            if (_left > 0f && _amplitude * (_left / _duration) >= amplitude)   // поточне (вже згасле) трясіння ще сильніше за нове
            {
                return;
            }
            _amplitude = amplitude;
            _duration = duration;
            _left = duration;
        }

        private void OnDestroy()
        {
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.SpellResolved -= OnSpellResolved;
        }

        private void OnTowerDestroyed(Tower tower)
        {
            if (tower.IsFortress) Shake(_feel.shakeFortress, _feel.shakeFortressTime);
            else Shake(_feel.shakeTower, _feel.shakeTowerTime);
        }

        private void OnSpellResolved(SpellData spell, Team caster, Vector2 point, int hits)
        {
            if (spell.effect == SpellEffect.Damage) Shake(_feel.shakeFireball, _feel.shakeFireballTime);
        }

        private void LateUpdate()
        {
            if (!_ready)
            {
                return;
            }
            if (_left <= 0f)
            {
                transform.position = _base;
                return;
            }
            _left -= Time.unscaledDeltaTime;
            float strength = _amplitude * Mathf.Clamp01(_left / _duration);       // лінійне згасання
            float t = Time.unscaledTime * _feel.shakeFrequency;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * strength);
            transform.position = _base + offset;
        }
    }
}
