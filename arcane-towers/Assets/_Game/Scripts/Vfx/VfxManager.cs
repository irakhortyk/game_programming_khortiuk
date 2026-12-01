// ============================================================
// Клас: VfxManager
// Відповідальність: представлення ефектів: слухає GameEvents (AttackPerformed, ProjectileHit, SpellCast, SpellResolved, TowerDestroyed, UnitSpawned,
//   UnitDied), створює префаби з VfxLibrary у потрібній точці й прибирає їх через Destroy(go, lifetime). Не більше maxActive активних — зайві пропускає.
//   Куля вогню: час життя і швидкість падіння підлаштовуються під SpellData.delay, щоб вибух збігся з нарахуванням шкоди. Без нього гра працює (headless).
// Хто викликає / від чого залежить: ArenaBootstrapper → Setup(library) (на Systems); ArenaInstaller.Start → Init() після GameEvents.ClearAll.
//   Читає Unit.Data.isRanged (ближній удар → іскри на цілі), Tower (постріл башти — іскри на цілі). Відписується в OnDestroy.
// Ключові правила GDD: §10 — ефекти обов'язкові; логіка про них не знає (§Р3).
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    public class VfxManager : MonoBehaviour
    {
        private const float HitOffsetY = 0.4f;        // іскри — на рівні тулуба, не ніг
        private const float TowerOffsetY = 1.0f;      // вибух — над підніжжям башти
        private const float DestroyMargin = 0.2f;     // запас до Destroy після останньої частинки

        [SerializeField] private VfxLibrary _library;

        private readonly List<GameObject> _active = new List<GameObject>();

        /// <summary>Живих ефектів зараз (тести, eval).</summary>
        public int ActiveCount
        {
            get
            {
                Prune();
                return _active.Count;
            }
        }

        public void Setup(VfxLibrary library)
        {
            _library = library;
        }

        /// <summary>Підписки на події бою. Викликати після GameEvents.ClearAll (ArenaInstaller.Start).</summary>
        public void Init()
        {
            Unsubscribe();
            GameEvents.AttackPerformed += OnAttack;
            GameEvents.ProjectileHit += OnProjectileHit;
            GameEvents.SpellCast += OnSpellCast;
            GameEvents.SpellResolved += OnSpellResolved;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.UnitSpawned += OnUnitSpawned;
            GameEvents.UnitDied += OnUnitDied;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            GameEvents.AttackPerformed -= OnAttack;
            GameEvents.ProjectileHit -= OnProjectileHit;
            GameEvents.SpellCast -= OnSpellCast;
            GameEvents.SpellResolved -= OnSpellResolved;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.UnitSpawned -= OnUnitSpawned;
            GameEvents.UnitDied -= OnUnitDied;
        }

        // Ближній удар юніта → іскри на цілі; постріл башти (миттєвий) → іскри влучання; дальній юніт — ефект дасть ProjectileHit.
        private void OnAttack(object attacker, ITargetable target)
        {
            Vector2 at = target.Position + Vector2.up * HitOffsetY;
            if (attacker is Unit unit && !unit.Data.isRanged)
            {
                Spawn(_library.meleeHit, at);
            }
            else if (attacker is Tower)
            {
                Spawn(_library.projectileHit, at);
            }
        }

        private void OnProjectileHit(Vector2 point, ITargetable target)
        {
            Spawn(_library.projectileHit, point);
        }

        private void OnSpellCast(SpellData spell, Team caster, Vector2 point)
        {
            if (spell.effect != SpellEffect.Damage || spell.delay <= 0f)
            {
                return;
            }
            GameObject go = Spawn(_library.fireballProjectile, point + Vector2.up * _library.fireballDropHeight, spell.delay + DestroyMargin);
            if (go == null)
            {
                return;
            }
            // Куля живе рівно delay і за цей час пролітає dropHeight — вибух збігається з SpellResolved.
            var ps = go.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = spell.delay;
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.y = -_library.fireballDropHeight / spell.delay;
        }

        private void OnSpellResolved(SpellData spell, Team caster, Vector2 point, int hits)
        {
            Spawn(spell.effect == SpellEffect.Damage ? _library.fireballExplosion : _library.heal, point);
        }

        private void OnTowerDestroyed(Tower tower)
        {
            Spawn(_library.towerDestroyed, tower.Position + Vector2.up * TowerOffsetY);
        }

        private void OnUnitSpawned(ITargetable unit)
        {
            Spawn(_library.deploy, unit.Position);
        }

        private void OnUnitDied(ITargetable unit)
        {
            Spawn(_library.unitDeath, unit.Position + Vector2.up * HitOffsetY);
        }

        /// <summary>Створює ефект у точці, якщо є префаб і не перевищено ліміт; lifetime ≤ 0 — порахувати з ParticleSystem. Повертає об'єкт або null.</summary>
        private GameObject Spawn(GameObject prefab, Vector2 at, float lifetime = 0f)
        {
            if (prefab == null || _library == null)
            {
                return null;
            }
            Prune();
            if (_active.Count >= _library.maxActive)
            {
                return null;
            }
            GameObject go = Instantiate(prefab, at, Quaternion.identity, transform);
            _active.Add(go);
            if (Application.isPlaying)
            {
                Destroy(go, lifetime > 0f ? lifetime : Lifetime(go) + DestroyMargin);
            }
            return go;
        }

        // Найдовша система в префабі: тривалість емісії + максимальний час життя частинки.
        private static float Lifetime(GameObject go)
        {
            float max = 0f;
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                float t = ps.main.duration + ps.main.startLifetime.constantMax;
                if (t > max) max = t;
            }
            return max;
        }

        // Знищені Unity-об'єкти стають «null» — прибираємо їх зі списку з кінця.
        private void Prune()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null) _active.RemoveAt(i);
            }
        }
    }
}
