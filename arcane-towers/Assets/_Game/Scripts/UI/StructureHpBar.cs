// ============================================================
// Клас: StructureHpBar
// Відповідальність: world-space смуга HP над спорудою (шар WorldUI): рамка й заповнення — Kenney UI Pack button_rectangle_flat (9-slice, SpriteRenderer
//   Sliced), заповнення кольору команди міняє size.x = ширина × Health.Fraction з фіксованим лівим ребром; число HP — TextMeshPro (3D). Після смерті
//   споруди смуга ховається. Лише візуал.
// Хто викликає / від чого залежить: ArenaVisualBuilder.BuildHpBars → Setup(tower, fill, number, width, height); UIManager.Init → Init() (підписка на
//   Health.Damaged/Healed/Died споруди, яка вже пройшла Tower.Init). Відписується в OnDestroy.
// Ключові правила GDD: HUD показує HP фортеці та башт (§10).
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using TMPro;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class StructureHpBar : MonoBehaviour
    {
        [SerializeField] private Tower _tower;
        [SerializeField] private SpriteRenderer _fill;   // Sliced-спрайт кольору команди
        [SerializeField] private TMP_Text _number;       // TextMeshPro (3D): поточне HP
        [SerializeField] private float _width;           // повна ширина заповнення, world units
        [SerializeField] private float _height;

        private Health _health;

        /// <summary>Частка заповнення (тести, eval).</summary>
        public float Fraction => _health == null ? 1f : _health.Fraction;

        public void Setup(Tower tower, SpriteRenderer fill, TMP_Text number, float width, float height)
        {
            _tower = tower;
            _fill = fill;
            _number = number;
            _width = width;
            _height = height;
        }

        /// <summary>Підписується на Health споруди (після Tower.Init) і малює поточне значення.</summary>
        public void Init()
        {
            _health = _tower.Health;
            _health.Damaged += OnChanged;
            _health.Healed += OnChanged;
            _health.Died += OnDied;
            Refresh();
        }

        private void OnChanged(Health health, float amount)
        {
            Refresh();
        }

        // Над руїнами смуга не потрібна.
        private void OnDied(Health health)
        {
            gameObject.SetActive(false);
        }

        // Sliced-спрайт: міняємо size.x, а не масштаб, щоб кути не деформувались; ширина не менша за висоту, щоб 9-slice не ламався.
        // Зсув ліворуч на половину «з'їденої» ширини тримає ліве ребро на місці.
        private void Refresh()
        {
            float fraction = _health.Fraction;
            float w = Mathf.Max(_width * fraction, _height);
            _fill.size = new Vector2(w, _height);
            Vector3 pos = _fill.transform.localPosition;
            pos.x = -(_width - w) * 0.5f;
            _fill.transform.localPosition = pos;
            if (_number != null)
            {
                _number.text = Mathf.CeilToInt(_health.Current).ToString();
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Damaged -= OnChanged;
                _health.Healed -= OnChanged;
                _health.Died -= OnDied;
            }
        }
    }
}
