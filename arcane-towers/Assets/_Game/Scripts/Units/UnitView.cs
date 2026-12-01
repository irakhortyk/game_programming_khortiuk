// ============================================================
// Клас: UnitView
// Відповідальність: вигляд юніта (префаб: Body зі SpriteRenderer + Animator, Shadow, Hp): щокадру передає аніматору IsMoving зі стану юніта,
//   флипає спрайт за напрямком руху/цілі, за подіями GameEvents вмикає тригери Attack/Dead; кільце під юнітом (поле _shadow, E8-T4) фарбує в колір
//   команди з GamePalette, SpriteFeedback (спалах, поява, згасання) прив'язує до Health; зміщує Body для ефектів:
//   поява — «падіння» з 0,3 тайла за 0,2 с (E4-T6), атака без кадрів (Дрон) — ривок на lungeDistance до цілі й назад. Смугу HP веде UnitHpBar.
//   Логіки не має і на неї не впливає (шкода — за таймером у UnitCombat).
// Хто викликає / від чого залежить: UnitFactory.Spawn → Bind(unit) після Unit.Init; UnitPrefabBuilder → Setup (Editor). Читає Unit.State/Position/Team/Health,
//   слухає GameEvents.AttackPerformed / UnitDied. LateUpdate — дозволений виняток для view-класів (CLAUDE.md).
// Ключові правила GDD: §Р9 — параметри аніматора IsMoving (bool), Attack, Dead (trigger); спрайти паку дивляться праворуч.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class UnitView : MonoBehaviour
    {
        public const string ParamIsMoving = "IsMoving";
        public const string ParamAttack = "Attack";
        public const string ParamDead = "Dead";
        private const float FlipEpsilon = 0.01f;    // менший зсув по x напрямок не змінює (рух майже вертикальний)
        private const float LungeDuration = 0.15f;  // с: ривок уперед і назад
        private const float SpawnDuration = 0.2f;   // с: поява
        private const float SpawnDrop = 0.3f;       // тайлів: з якої висоти «падає» Body при появі

        private static readonly int IsMovingHash = Animator.StringToHash(ParamIsMoving);
        private static readonly int AttackHash = Animator.StringToHash(ParamAttack);
        private static readonly int DeadHash = Animator.StringToHash(ParamDead);
        private static readonly Color PlayerShadow = new Color(GamePalette.PlayerLight.r, GamePalette.PlayerLight.g, GamePalette.PlayerLight.b, 0.9f);
        private static readonly Color EnemyShadow = new Color(GamePalette.Enemy.r, GamePalette.Enemy.g, GamePalette.Enemy.b, 0.9f);

        private const float SpreadX = 0.42f, SpreadY = 0.16f;   // E8-T9: макс. візуальний розсув юнітів (тайлів), лише вигляд; рецензія v1.2: було 0,28 / 0,1 — на мосту все ще купа

        [SerializeField] private Transform _body;          // Body: SpriteRenderer + Animator; зміщується ефектами
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _shadow;
        [SerializeField] private UnitHpBar _hpBar;         // може бути null (старі префаби)
        [SerializeField] private float _lungeDistance;     // > 0 — атака без кадрів: ривок до цілі (тайлів)
        [SerializeField] private float _animatorSpeed = 1f; // Animator.speed не серіалізується в префаб, тому ставимо в Bind (Голем 0,5)

        private Unit _unit;
        private Vector3 _bodyRestPos;
        private Vector2 _lastPos;
        private Vector2 _lungeDir;
        private float _lungeTimer;   // > 0 — ривок триває
        private float _spawnTimer;   // > 0 — падіння при появі триває

        /// <summary>Editor (UnitPrefabBuilder): зв'язує посилання префаба.</summary>
        public void Setup(Transform body, SpriteRenderer sprite, Animator animator, SpriteRenderer shadow, UnitHpBar hpBar, float lungeDistance, float animatorSpeed)
        {
            _body = body;
            _sprite = sprite;
            _animator = animator;
            _shadow = shadow;
            _hpBar = hpBar;
            _lungeDistance = lungeDistance;
            _animatorSpeed = animatorSpeed;
        }

        /// <summary>Прив'язує вигляд до юніта: тінь кольору команди, підписки, ефект появи. Викликає UnitFactory після Unit.Init.</summary>
        public void Bind(Unit unit)
        {
            _unit = unit;
            _lastPos = unit.Position;
            Spread(unit.InstanceId);                                    // E8-T9: до запам'ятовування позиції тіла
            _bodyRestPos = _body.localPosition;
            _animator.speed = _animatorSpeed;
            _spawnTimer = SpawnDuration;
            if (_shadow != null)
            {
                _shadow.color = unit.Team == Team.Player ? PlayerShadow : EnemyShadow;
            }
            if (_hpBar != null)
            {
                _hpBar.Bind(unit.Health);
            }
            SpriteFeedback feedback = GetComponent<SpriteFeedback>();   // E8-T4; у старих префабах нема
            if (feedback != null)
            {
                feedback.Bind(unit.Health, true, true);
            }
            GameEvents.AttackPerformed += OnAttack;
            GameEvents.UnitDied += OnUnitDied;
        }

        private void OnDestroy()
        {
            GameEvents.AttackPerformed -= OnAttack;
            GameEvents.UnitDied -= OnUnitDied;
        }

        // E8-T9: юніти, що стоять в одній точці (міст, бій біля башти), зливались у купу. Картинка (тіло, тінь, кільце, смуга HP) зсувається
        // на сталий зсув за InstanceId — до ±SpreadX / ±SpreadY тайла. Логічна позиція юніта не змінюється; детерміновано, без Random.
        private void Spread(int id)
        {
            var offset = new Vector3(((id * 7) % 5 - 2) * SpreadX * 0.5f, ((id * 3) % 3 - 1) * SpreadY, 0f);
            foreach (Transform child in transform)
            {
                child.localPosition += offset;
            }
        }

        // Лише читає стан юніта й рухає картинку; нічого не рахує для гри.
        private void LateUpdate()
        {
            if (_unit == null)
            {
                return;
            }
            Vector2 pos = _unit.Position;
            bool moving = _unit.State == UnitState.Moving;
            _animator.SetBool(IsMovingHash, moving);
            if (moving)
            {
                FaceTowards(pos.x - _lastPos.x);
            }
            _lastPos = pos;
            _body.localPosition = _bodyRestPos + SpawnOffset(Time.deltaTime) + LungeOffset(Time.deltaTime);
        }

        private void OnAttack(object attacker, ITargetable target)
        {
            if (!ReferenceEquals(attacker, _unit))
            {
                return;
            }
            FaceTowards(target.Position.x - _unit.Position.x);
            _animator.SetTrigger(AttackHash);
            if (_lungeDistance > 0f)
            {
                _lungeDir = (target.Position - _unit.Position).normalized;
                _lungeTimer = LungeDuration;
            }
        }

        private void OnUnitDied(ITargetable unit)
        {
            if (!ReferenceEquals(unit, _unit))
            {
                return;
            }
            _animator.SetBool(IsMovingHash, false);
            _animator.SetTrigger(DeadHash);
            _lungeTimer = 0f;
            _spawnTimer = 0f;
        }

        /// <summary>Спрайти паку дивляться праворуч: flipX, коли рух/ціль ліворуч.</summary>
        private void FaceTowards(float dx)
        {
            if (dx > FlipEpsilon)
            {
                _sprite.flipX = false;
            }
            else if (dx < -FlipEpsilon)
            {
                _sprite.flipX = true;
            }
        }

        // Поява: Body стартує на SpawnDrop вище і лінійно опускається на місце за SpawnDuration.
        private Vector3 SpawnOffset(float dt)
        {
            if (_spawnTimer <= 0f)
            {
                return Vector3.zero;
            }
            _spawnTimer -= dt;
            return Vector3.up * (SpawnDrop * Mathf.Clamp01(_spawnTimer / SpawnDuration));
        }

        // Ривок «трикутником»: перша половина часу — вперед на _lungeDistance, друга — назад.
        private Vector3 LungeOffset(float dt)
        {
            if (_lungeTimer <= 0f)
            {
                return Vector3.zero;
            }
            _lungeTimer -= dt;
            float t = Mathf.Clamp01(1f - _lungeTimer / LungeDuration);   // 0 → 1
            float k = t < 0.5f ? t * 2f : (1f - t) * 2f;                   // 0 → 1 → 0
            return (Vector3)(_lungeDir * (_lungeDistance * k));
        }
    }
}
