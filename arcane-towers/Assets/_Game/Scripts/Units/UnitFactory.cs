// ============================================================
// Клас: UnitFactory
// Відповідальність: створює юнітів і снаряди в сцені: GameObject з Unit + Init; вигляд — дочірній екземпляр UnitData.visualPrefabPlayer/Enemy
//   (UnitView.Bind, E4-T3) або, якщо префаба немає, квадрат-спрайт (розмір bodyRadius × 2, колір команди, шар Units або Air + тінь).
//   SpawnCard — spawnCount юнітів карти з детермінованим розкидом по колу. Єдине місце, де логіка зустрічається зі спрайтами юнітів.
// Хто викликає / від чого залежить: CardPlayService і ШІ → SpawnCard; AgentScripts/DebugSpawnPanel → Spawn; Unit → SpawnProjectile через ArenaContext.Factory.
//   Живе на Systems; Setup(спрайт, контейнер Units) ставить бутстрапер, Init(loop, ctx) — ArenaInstaller.Start (у тестах — TestArena).
// Ключові правила GDD: §Р5 — Air на окремому шарі (+ тінь −0,3 по y); §Р6 — розмір із bodyRadius, Лучник ×2 через CardData.spawnCount.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class UnitFactory : MonoBehaviour
    {
        private const float ProjectileSize = 0.2f;
        private static readonly Color PlayerColor = new Color(0.30f, 0.90f, 0.60f);
        private static readonly Color EnemyColor = new Color(0.95f, 0.45f, 0.20f);
        private static readonly Color ProjectileColor = new Color(1f, 1f, 0.6f);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Vector2 ShadowOffset = new Vector2(0f, -0.3f);   // тінь під літаючим юнітом

        private const float ArrowScale = 0.5f;            // стріла 64×128 px (1×2 т) → 0,5×1 т

        [SerializeField] private Sprite _square;          // проставляє ArenaBootstrapper
        [SerializeField] private Transform _unitsParent;  // контейнер «Units» у сцені (бутстрапер) або корінь тестової арени
        [SerializeField] private Sprite _arrow;           // спрайт снаряда (E4-T7); null — квадратик
        [SerializeField] private GameObject _projectileTrail;   // префаб сліду снаряда (VfxLibrary.arrowTrail); null — без сліду
        private bool _headless;                           // симулятор (E6-T1): ніяких префабів вигляду, лише квадрати

        private BattleLoop _loop;
        private ArenaContext _ctx;

        /// <summary>Спрайт для квадратів і батьківський об'єкт для всього, що спавниться. Викликає бутстрапер.</summary>
        public void Setup(Sprite square, Transform unitsParent)
        {
            _square = square;
            _unitsParent = unitsParent;
        }

        /// <summary>Вигляд снаряда (E4-T7): спрайт стріли й префаб сліду. Викликає бутстрапер; без виклику — квадратик без сліду (тести).</summary>
        public void SetupProjectileVisual(Sprite arrow, GameObject trail)
        {
            _arrow = arrow;
            _projectileTrail = trail;
        }

        /// <summary>Headless-режим (BattleSimulator): префаби вигляду ігноруються — квадрати без Animator/UnitView, швидше й без Play.</summary>
        public void SetHeadless(bool headless)
        {
            _headless = headless;
        }

        /// <summary>Посилання на цикл бою й карту арени. Викликає ArenaInstaller.Start.</summary>
        public void Init(BattleLoop loop, ArenaContext ctx)
        {
            _loop = loop;
            _ctx = ctx;
        }

        /// <summary>Створює юніта команди team на дорозі lane в точці pos і викликає Init. Вигляд — префаб команди (E4-T3) або сірий квадрат.</summary>
        public Unit Spawn(UnitData data, Team team, LaneId lane, Vector2 pos)
        {
            GameObject prefab = _headless ? null : (team == Team.Player ? data.visualPrefabPlayer : data.visualPrefabEnemy);
            GameObject go = prefab != null ? MakeWithVisual(data, team, pos, prefab) : MakeSquareUnit(data, team, pos);
            Unit unit = go.AddComponent<Unit>();
            unit.Init(data, team, _ctx.GetLane(lane), _loop, _ctx);
            UnitView view = go.GetComponentInChildren<UnitView>();
            if (view != null)
            {
                view.Bind(unit);
            }
            return unit;
        }

        // Логіка на корені, картинка — дочірній екземпляр префаба (Body + Shadow + UnitView).
        private GameObject MakeWithVisual(UnitData data, Team team, Vector2 pos, GameObject prefab)
        {
            var go = new GameObject(data.displayName + "_" + team);
            go.transform.SetParent(_unitsParent);
            go.transform.position = pos;
            GameObject visual = Instantiate(prefab, go.transform);
            visual.name = "View";
            visual.transform.localPosition = Vector3.zero;
            return go;
        }

        // «Сіра» битва (тести, юніт без префаба): квадрат кольору команди, для Air — ще тінь.
        private GameObject MakeSquareUnit(UnitData data, Team team, Vector2 pos)
        {
            bool air = data.kind == TargetKind.Air;
            float size = data.bodyRadius * 2f;
            GameObject go = MakeSquare(data.displayName + "_" + team, pos, size, team == Team.Player ? PlayerColor : EnemyColor,
                air ? SortingLayerNames.Air : SortingLayerNames.Units);
            if (air)
            {
                GameObject shadow = MakeSquare("Shadow", pos + ShadowOffset, size, ShadowColor, SortingLayerNames.Units);
                shadow.transform.SetParent(go.transform);
            }
            return go;
        }

        /// <summary>Спавнить card.spawnCount юнітів card.unit навколо pos з розкидом card.spawnSpread (лише для kind = Troop).</summary>
        public Unit[] SpawnCard(CardData card, Team team, LaneId lane, Vector2 pos)
        {
            var units = new Unit[card.spawnCount];
            for (int i = 0; i < card.spawnCount; i++)
            {
                units[i] = Spawn(card.unit, team, lane, pos + SpreadOffset(i, card.spawnCount, card.spawnSpread));
            }
            return units;
        }

        /// <summary>Зміщення i-го з count юнітів: рівномірно по колу радіуса spread (детерміновано, без Random). Один юніт — без зміщення.</summary>
        public static Vector2 SpreadOffset(int index, int count, float spread)
        {
            if (count <= 1 || spread <= 0f)
            {
                return Vector2.zero;
            }
            float angle = Mathf.PI * 2f * index / count;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spread;
        }

        /// <summary>Снаряд: стріла (повертається за польотом, ProjectileView) + слід, або квадратик 0,2 на шарі Vfx, якщо вигляд не заданий.</summary>
        public Projectile SpawnProjectile(ITargetable target, Vector2 from, float damage, float speed)
        {
            Projectile p = Projectile.Create(target, from, damage, speed, _loop);
            p.transform.SetParent(_unitsParent);
            if (_arrow != null)
            {
                AddArrowView(p.gameObject);
            }
            else
            {
                AddSquareView(p.gameObject, ProjectileSize, ProjectileColor, SortingLayerNames.Vfx);
            }
            if (_projectileTrail != null)
            {
                Instantiate(_projectileTrail, p.transform).name = "Trail";
            }
            return p;
        }

        private void AddArrowView(GameObject projectile)
        {
            var view = new GameObject("View");
            view.transform.SetParent(projectile.transform);
            view.transform.localPosition = Vector3.zero;
            view.transform.localScale = Vector3.one * ArrowScale;
            var sr = view.AddComponent<SpriteRenderer>();
            sr.sprite = _arrow;
            sr.sortingLayerName = SortingLayerNames.Vfx;
            view.AddComponent<ProjectileView>();
        }

        private GameObject MakeSquare(string name, Vector2 pos, float size, Color color, string layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_unitsParent);
            go.transform.position = pos;
            AddSquareView(go, size, color, layer);
            return go;
        }

        // Квадрат size × size world units зі спрайта Square (масштаб через localScale).
        private void AddSquareView(GameObject go, float size, Color color, string layer)
        {
            Vector2 spriteSize = _square.bounds.size;
            go.transform.localScale = new Vector3(size / spriteSize.x, size / spriteSize.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _square;
            sr.color = color;
            sr.sortingLayerName = layer;
        }
    }
}
