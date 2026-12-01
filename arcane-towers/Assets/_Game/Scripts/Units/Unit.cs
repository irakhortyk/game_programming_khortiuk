// ============================================================
// Клас: Unit
// Відповідальність: юніт на арені: ціль (ITargetable) + крок логіки (ITickable) зі state machine Moving/Attacking/Dead.
//   Moving: є ціль в огляді → у радіусі атаки переходить в Attacking, інакше йде до неї; нема цілі → дорогою до цілі дороги.
//   Attacking: удар за кулдауном (ближній — миттєво, дальній — снаряд); ціль зникла/вийшла з радіусу → Moving. Dead: нічого.
// Хто викликає / від чого залежить: UnitFactory.Spawn (або тест) → Init; BattleLoop → Tick; Health, UnitMovement, UnitCombat, ArenaContext;
//   GameEvents.UnitSpawned/UnitDied/AttackPerformed. Destroy(0,5 с) лише в Play — у EditMode-тестах об'єкт прибирає фікстура.
// Ключові правила GDD: п.5 — знайти ціль → бити в радіусі → інакше йти до неї → після знищення шукати далі → без ворогів іти дорогою;
//   §Р3 — enum + switch; §Р6 — усі цифри з UnitData.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class Unit : MonoBehaviour, ITargetable, ITickable
    {
        private const float DeathDestroyDelay = 0.5f;
        private static readonly Color DeadColor = new Color(0.3f, 0.3f, 0.3f);

        private UnitData _data;
        private Team _team;
        private LanePath _lane;
        private BattleLoop _loop;
        private ArenaContext _ctx;
        private Health _health;
        private UnitMovement _movement;
        private UnitCombat _combat;
        private SpriteRenderer _view;
        private int _instanceId;

        public UnitState State { get; private set; }
        public UnitData Data => _data;
        public Health Health => _health;
        public UnitMovement Movement => _movement;
        public UnitCombat Combat => _combat;
        public LanePath Lane => _lane;

        public int InstanceId => _instanceId;
        public Team Team => _team;
        public TargetKind Kind => _data.kind;
        public Vector2 Position => transform.position;
        public float Radius => _data.bodyRadius;
        public bool IsAlive => _health != null && _health.IsAlive;

        /// <summary>Налаштовує юніта: HP, маршрут, бій, реєстрація в UnitRegistry і BattleLoop, подія UnitSpawned.</summary>
        public void Init(UnitData data, Team team, LanePath lane, BattleLoop loop, ArenaContext ctx)
        {
            _data = data;
            _team = team;
            _lane = lane;
            _loop = loop;
            _ctx = ctx;
            _instanceId = UnitRegistry.NextInstanceId();
            _view = GetComponent<SpriteRenderer>();
            _health = GetComponent<Health>();
            if (_health == null)
            {
                _health = gameObject.AddComponent<Health>();
            }
            _health.Init(data.maxHp);
            _health.Died -= OnDied;
            _health.Died += OnDied;
            Vector2 bridge = ctx.GetBridge(lane.LaneId);
            _movement = new UnitMovement(lane, team, data.kind, bridge, ctx.Config.riverMinY, ctx.Config.riverMaxY, Position);
            _combat = new UnitCombat(data, team);
            State = UnitState.Moving;
            UnitRegistry.Register(this);
            loop.Register(this);
            GameEvents.RaiseUnitSpawned(this);
        }

        /// <summary>Шкода юніту (через Health).</summary>
        public void TakeDamage(float amount)
        {
            _health.TakeDamage(amount);
        }

        /// <summary>Лікування (через Health): не вище maxHp, мертвого не оживляє.</summary>
        public void Heal(float amount)
        {
            _health.Heal(amount);
        }

        /// <summary>Крок state machine.</summary>
        public void Tick(float dt)
        {
            switch (State)
            {
                case UnitState.Moving:
                    TickMoving(dt);
                    break;
                case UnitState.Attacking:
                    TickAttacking(dt);
                    break;
                case UnitState.Dead:
                    break;
            }
        }

        private void TickMoving(float dt)
        {
            CombatDecision d = _combat.Evaluate(Position, Radius, dt);
            if (d.Target == null)
            {
                MoveAlongLane(dt);
                return;
            }
            if (d.InRange)
            {
                State = UnitState.Attacking;
                return;
            }
            Vector2 destination = _movement.GetChaseDestination(Position, d.Target.Position);
            transform.position = UnitMovement.Step(Position, destination, _data.moveSpeed, dt);
        }

        private void TickAttacking(float dt)
        {
            CombatDecision d = _combat.Evaluate(Position, Radius, dt);
            if (d.Target == null || !d.InRange)
            {
                State = UnitState.Moving;
                return;
            }
            if (!_combat.TryAttack(dt))
            {
                return;
            }
            if (_data.isRanged)
            {
                SpawnProjectile(d.Target);
            }
            else
            {
                d.Target.TakeDamage(_data.damage);
            }
            GameEvents.RaiseAttack(this, d.Target);
        }

        private void MoveAlongLane(float dt)
        {
            Tower objective = _ctx.GetLaneObjective(_team, _lane.LaneId);
            Vector2 destination = _movement.GetLaneDestination(Position, objective.Position);
            transform.position = UnitMovement.Step(Position, destination, _data.moveSpeed, dt);
        }

        // Через фабрику (зі спрайтом) або голий снаряд, якщо фабрики нема (тести).
        private void SpawnProjectile(ITargetable target)
        {
            if (_ctx.Factory != null)
            {
                _ctx.Factory.SpawnProjectile(target, Position, _data.damage, _data.projectileSpeed);
                return;
            }
            Projectile.Create(target, Position, _data.damage, _data.projectileSpeed, _loop);
        }

        // За подією Health.Died: Dead, зняти з реєстру й циклу, посіріти, повідомити гру, прибрати об'єкт через 0,5 с (лише в Play).
        private void OnDied(Health health)
        {
            State = UnitState.Dead;
            UnitRegistry.Unregister(this);
            _loop.Unregister(this);
            if (_view != null)
            {
                _view.color = DeadColor;
            }
            GameEvents.RaiseUnitDied(this);
            if (Application.isPlaying)
            {
                Destroy(gameObject, DeathDestroyDelay);
            }
        }
    }
}
