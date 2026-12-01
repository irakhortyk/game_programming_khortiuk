// ============================================================
// Клас: Projectile
// Відповідальність: снаряд дальнього бою: летить до поточної позиції цілі, при досягненні краю її тіла (≤ 0,2) наносить шкоду і зникає;
//   якщо ціль загинула дорогою — зникає без шкоди. Без фізики й корутин.
// Хто викликає / від чого залежить: Unit (дальній бій) через UnitFactory.SpawnProjectile або Projectile.Create (без спрайта, для тестів);
//   BattleLoop → Tick. Destroy лише в Play; у EditMode-тестах об'єкт прибирає тест.
// Ключові правила GDD: §Р6 — projectileSpeed з UnitData; снаряд не промахується.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class Projectile : MonoBehaviour, ITickable
    {
        public const float HitDistance = 0.2f;

        private ITargetable _target;
        private float _damage;
        private float _speed;
        private BattleLoop _loop;
        private bool _done;

        /// <summary>true після влучання або зникнення (для тестів).</summary>
        public bool IsDone => _done;

        /// <summary>Створює порожній GameObject зі снарядом у точці from і запускає його.</summary>
        public static Projectile Create(ITargetable target, Vector2 from, float damage, float speed, BattleLoop loop)
        {
            var go = new GameObject("Projectile");
            go.transform.position = from;
            Projectile p = go.AddComponent<Projectile>();
            p.Init(target, damage, speed, loop);
            return p;
        }

        /// <summary>Налаштовує снаряд і реєструє його в циклі.</summary>
        public void Init(ITargetable target, float damage, float speed, BattleLoop loop)
        {
            _target = target;
            _damage = damage;
            _speed = speed;
            _loop = loop;
            _done = false;
            loop.Register(this);
        }

        /// <summary>Крок польоту.</summary>
        public void Tick(float dt)
        {
            if (_done)
            {
                return;
            }
            if (_target == null || !_target.IsAlive)
            {
                Finish();
                return;
            }
            Vector2 next = Vector2.MoveTowards(transform.position, _target.Position, _speed * dt);
            transform.position = next;
            if (Vector2.Distance(next, _target.Position) - _target.Radius <= HitDistance)
            {
                _target.TakeDamage(_damage);
                GameEvents.RaiseProjectileHit(next, _target);   // для VFX влучання (E4-T7)
                Finish();
            }
        }

        private void Finish()
        {
            _done = true;
            _loop.Unregister(this);
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
        }
    }
}
