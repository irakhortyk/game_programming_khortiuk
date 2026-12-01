// ============================================================
// Клас: DamageNumbers
// Відповідальність: спливаючі числа (E8-T4): «−N» над спорудою на кожну шкоду і над юнітами — лише від заклинань («−N» фаєрбол, «+N» лікування).
//   Як відрізнити заклинання: SpellCaster спершу наносить шкоду/лікування (Health.Damaged/Healed юнітів → черга _pending), одразу потім кидає
//   SpellResolved → черга показується; удари мечем і стріли по юнітах до кінця кадру просто відкидаються. Об'єкти — з пулу (ObjectPool), без
//   Instantiate на кожен удар. Лише вигляд.
// Хто викликає / від чого залежить: FeelBuilder (Editor) → Setup(font, outline, feel); ArenaInstaller.Start → Init(ctx) після GameEvents.ClearAll.
//   Слухає Health споруд, GameEvents.UnitSpawned/UnitDied/SpellResolved. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §10 — видимий відгук на шкоду; логіка про числа не знає.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace ArcaneTowers.Vfx
{
    public class DamageNumbers : MonoBehaviour
    {
        private const float StartHeight = 1.2f;          // тайлів над точкою цілі

        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Material _outline;
        [SerializeField] private FeelSettings _feel;

        private struct Live { public TextMeshPro Text; public Vector3 Start; public float Age; }
        private struct Pending { public Vector2 Pos; public float Amount; public bool Heal; }

        private readonly List<Live> _live = new List<Live>();
        private readonly List<Pending> _pending = new List<Pending>();
        private readonly Dictionary<Health, Unit> _units = new Dictionary<Health, Unit>();
        private readonly List<Tower> _towers = new List<Tower>();
        private ObjectPool<TextMeshPro> _pool;

        /// <summary>Кількість чисел у польоті (тести, eval).</summary>
        public int LiveCount => _live.Count;
        /// <summary>Скільки об'єктів створено пулом за весь час — не росте, якщо пул працює (eval E8-T4).</summary>
        public int CreatedCount { get; private set; }

        public void Setup(TMP_FontAsset font, Material outline, FeelSettings feel)
        {
            _font = font;
            _outline = outline;
            _feel = feel;
        }

        /// <summary>Підписки на Health 6 споруд і на появу/смерть юнітів та спрацювання заклинань. Викликати після GameEvents.ClearAll.</summary>
        public void Init(ArenaContext ctx)
        {
            _pool = new ObjectPool<TextMeshPro>(Create, t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false),
                null, true, _feel.numberPoolSize);
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                Watch(ctx.GetTower(team, LaneId.Left));
                Watch(ctx.GetTower(team, LaneId.Right));
                Watch(ctx.GetFortress(team));
            }
            GameEvents.UnitSpawned += OnUnitSpawned;
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.SpellResolved += OnSpellResolved;
        }

        private void Watch(Tower tower)
        {
            _towers.Add(tower);
            tower.Health.Damaged += OnStructureDamaged;
        }

        private void OnDestroy()
        {
            GameEvents.UnitSpawned -= OnUnitSpawned;
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.SpellResolved -= OnSpellResolved;
            foreach (Tower t in _towers) if (t != null) t.Health.Damaged -= OnStructureDamaged;
            foreach (Health h in _units.Keys) { h.Damaged -= OnUnitDamaged; h.Healed -= OnUnitHealed; }
        }

        private void OnStructureDamaged(Health health, float amount)
        {
            Show(health.transform.position, amount, false);
        }

        private void OnUnitSpawned(ITargetable target)
        {
            if (target is Unit unit && !_units.ContainsKey(unit.Health))
            {
                _units[unit.Health] = unit;
                unit.Health.Damaged += OnUnitDamaged;
                unit.Health.Healed += OnUnitHealed;
            }
        }

        private void OnUnitDied(ITargetable target)
        {
            if (target is Unit unit && _units.Remove(unit.Health))
            {
                unit.Health.Damaged -= OnUnitDamaged;
                unit.Health.Healed -= OnUnitHealed;
            }
        }

        private void OnUnitDamaged(Health health, float amount)
        {
            _pending.Add(new Pending { Pos = health.transform.position, Amount = amount, Heal = false });
        }

        private void OnUnitHealed(Health health, float amount)
        {
            _pending.Add(new Pending { Pos = health.transform.position, Amount = amount, Heal = true });
        }

        // Заклинання щойно спрацювало: усе, що набралось у черзі в цьому ж виклику, — його шкода чи лікування.
        private void OnSpellResolved(SpellData spell, Team caster, Vector2 point, int hits)
        {
            float reach = spell.radius + 1f;                 // удар мечем того ж кадру далі від центру — не від заклинання
            foreach (Pending p in _pending)
            {
                if (Vector2.Distance(p.Pos, point) <= reach) Show(p.Pos, p.Amount, p.Heal);
            }
            _pending.Clear();
        }

        private void Show(Vector2 pos, float amount, bool heal)
        {
            if (_pool == null || amount <= 0f) return;
            TextMeshPro text = _pool.Get();
            text.text = (heal ? "+" : "-") + Mathf.RoundToInt(amount);   // ASCII-дефіс: «−» (U+2212) немає в атласі HeadFont — тягнув би fallback
            text.color = heal ? _feel.numberHealColor : _feel.numberDamageColor;
            var start = new Vector3(pos.x, pos.y + StartHeight, 0f);
            text.transform.position = start;
            _live.Add(new Live { Text = text, Start = start, Age = 0f });
        }

        private TextMeshPro Create()
        {
            CreatedCount++;
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.font = _font;
            text.fontSharedMaterial = _outline;
            text.fontSize = _feel.numberFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(5f, 1.4f);   // E8-T8: «-3000» шрифтом 9 (E8-T7) не влазило в 3 × 1
            text.sortingLayerID = SortingLayer.NameToID(SortingLayerNames.WorldUI);
            text.sortingOrder = 10;
            return text;
        }

        // Політ угору й згасання; удари не від заклинань, що лишились у черзі, відкидаються.
        private void LateUpdate()
        {
            _pending.Clear();
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Live n = _live[i];
                n.Age += Time.deltaTime;
                float t = Mathf.Clamp01(n.Age / _feel.numberLifetime);
                n.Text.transform.position = n.Start + new Vector3(0f, _feel.numberRise * (1f - (1f - t) * (1f - t)), 0f);
                Color c = n.Text.color;
                c.a = 1f - t * t;
                n.Text.color = c;
                if (t >= 1f)
                {
                    _pool.Release(n.Text);
                    _live.RemoveAt(i);
                }
                else
                {
                    _live[i] = n;
                }
            }
        }
    }
}
