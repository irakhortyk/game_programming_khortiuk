// ============================================================
// Клас: UnitHpBar
// Відповідальність: маленька смуга HP над юнітом (два квадрати Square на шарі WorldUI): схована, поки юніт цілий; з'являється після першої шкоди,
//   масштаб заповнення по x = Health.Fraction з фіксованим лівим ребром; після смерті ховається. Лише візуал.
// Хто викликає / від чого залежить: UnitPrefabBuilder → Setup (Editor, вузол «Hp» у префабі); UnitView.Bind → Bind(unit.Health). Слухає Health.Damaged/Healed/Died.
// Ключові правила GDD: §10 — читабельність бою; смуга не заважає, поки HP повне.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class UnitHpBar : MonoBehaviour
    {
        [SerializeField] private Transform _fill;        // квадрат кольору команди (масштаб = розмір)
        [SerializeField] private float _width;           // повна ширина заповнення, тайлів
        [SerializeField] private float _fullScaleX;      // localScale.x заповнення при 100 % HP

        private Health _health;

        /// <summary>Editor (UnitPrefabBuilder): посилання й розміри.</summary>
        public void Setup(Transform fill, float width)
        {
            _fill = fill;
            _width = width;
            _fullScaleX = fill.localScale.x;
        }

        /// <summary>Підписується на Health юніта; смуга схована до першої шкоди.</summary>
        public void Bind(Health health)
        {
            Unbind();
            _health = health;
            gameObject.SetActive(false);
            health.Damaged += OnChanged;
            health.Healed += OnChanged;
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_health == null)
            {
                return;
            }
            _health.Damaged -= OnChanged;
            _health.Healed -= OnChanged;
            _health.Died -= OnDied;
            _health = null;
        }

        private void OnChanged(Health health, float amount)
        {
            if (!health.IsAlive)
            {
                return;
            }
            gameObject.SetActive(true);
            Refresh();
        }

        private void OnDied(Health health)
        {
            gameObject.SetActive(false);
        }

        // Масштаб по x = частка, зсув ліворуч на половину «з'їденої» ширини — ліве ребро стоїть на місці.
        private void Refresh()
        {
            float fraction = _health.Fraction;
            Vector3 scale = _fill.localScale;
            scale.x = _fullScaleX * fraction;
            _fill.localScale = scale;
            Vector3 pos = _fill.localPosition;
            pos.x = -_width * (1f - fraction) * 0.5f;
            _fill.localPosition = pos;
        }
    }
}
