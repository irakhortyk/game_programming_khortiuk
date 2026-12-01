// ============================================================
// Клас: Tower
// Відповідальність: башта або фортеця: ціль (ITargetable) і стрілець (ITickable). Тримає Health, щокроку бере найближчого ворога в радіусі
//   й б'є миттєво з кулдауном attackInterval. Після смерті знімається з реєстру й циклу і кидає GameEvents.TowerDestroyed; вигляд не чіпає (руїни показує TowerView).
// Хто викликає / від чого залежить: ArenaInstaller.Start → Init; BattleLoop → Tick; TargetSelector + UnitRegistry для пошуку цілі; Health для HP.
//   Не викликає Destroy — зруйнована башта лишається в сцені (TowerView міняє спрайт на руїни).
// Ключові правила GDD: §Р5 — цілі Ground|Air; §Р6 — Башта 1500/90/0,8 с/7,5; Фортеця 3000/110/1,0 с/7,0 (усе з TowerData).
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Buildings
{
    public class Tower : MonoBehaviour, ITargetable, ITickable
    {
        private TowerData _data;
        private Team _team;
        private LaneId? _lane;            // null — фортеця (дороги не має)
        private BattleLoop _loop;
        private Health _health;
        private ITargetable _target;
        private float _cooldown;          // секунд до наступного пострілу; ≤ 0 — можна стріляти
        private int _instanceId;          // з UnitRegistry.NextInstanceId (GetInstanceID у Unity 6.6 застарів)

        public int InstanceId => _instanceId;
        public Team Team => _team;
        public TargetKind Kind => TargetKind.Building;
        public Vector2 Position => transform.position;
        public float Radius => _data.bodyRadius;
        public bool IsAlive => _health != null && _health.IsAlive;

        public bool IsFortress => _data.isFortress;
        public LaneId? Lane => _lane;
        public Health Health => _health;
        public ITargetable CurrentTarget => _target;

        /// <summary>Налаштовує башту: HP з даних, реєстрація в UnitRegistry і BattleLoop. Можна викликати повторно (перезапуск матчу).</summary>
        public void Init(TowerData data, Team team, LaneId? lane, BattleLoop loop)
        {
            _data = data;
            _team = team;
            _lane = lane;
            _loop = loop;
            _instanceId = UnitRegistry.NextInstanceId();
            _health = GetComponent<Health>();
            if (_health == null)
            {
                _health = gameObject.AddComponent<Health>();
            }
            _health.Init(data.maxHp);
            _health.Died -= OnDied;   // щоб повторний Init не подвоїв підписку
            _health.Died += OnDied;
            _target = null;
            _cooldown = 0f;           // перший постріл — одразу, як з'явиться ціль
            UnitRegistry.Register(this);
            loop.Register(this);
        }

        /// <summary>Шкода башті (через Health).</summary>
        public void TakeDamage(float amount)
        {
            _health.TakeDamage(amount);
        }

        /// <summary>Лікування (через Health). Заклинання споруд не лікують — SpellArea відкидає Building.</summary>
        public void Heal(float amount)
        {
            _health.Heal(amount);
        }

        /// <summary>Крок: кулдаун, перевибір цілі, постріл.</summary>
        public void Tick(float dt)
        {
            if (!IsAlive)
            {
                return;
            }
            _cooldown -= dt;
            if (!IsValidTarget(_target))
            {
                // sightRange = attackRange + власний радіус: тоді умова FindBest збігається з IsInAttackRange.
                _target = TargetSelector.FindBest(Position, _team, _data.targets, _data.attackRange + Radius, UnitRegistry.All);
            }
            if (_target == null || _cooldown > 0f)
            {
                return;
            }
            _target.TakeDamage(_data.damage);
            GameEvents.RaiseAttack(this, _target);
            _cooldown = _data.attackInterval;
        }

        private bool IsValidTarget(ITargetable target)
        {
            return target != null && target.IsAlive && TargetSelector.IsInAttackRange(Position, Radius, target, _data.attackRange);
        }

        // За подією Health.Died: зняти з реєстру й циклу, повідомити гру. Died приходить рівно один раз; вигляд руїн — справа TowerView.
        private void OnDied(Health health)
        {
            UnitRegistry.Unregister(this);
            _loop.Unregister(this);
            GameEvents.RaiseTowerDestroyed(this);
        }
    }
}
