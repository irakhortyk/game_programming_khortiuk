// ============================================================
// Клас: UnitCombat
// Відповідальність: бойова «голова» юніта: тримає поточну ціль, перевибирає раз на 0,25 с, відпускає мертву або далеку (sightRange × 1,2),
//   рахує кулдаун атаки. Звичайний клас без MonoBehaviour.
// Хто викликає / від чого залежить: Unit створює в Init, викликає Evaluate і TryAttack у Tick; TargetSelector + UnitRegistry.All для пошуку;
//   UnitCombatTests.
// Ключові правила GDD: §Р5 — найближча допустима ціль в огляді; утримання до sightRange × 1,2; перевибір раз на 0,25 с.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class UnitCombat
    {
        public const float RetargetInterval = 0.25f;   // §Р5
        public const float HoldRangeFactor = 1.2f;     // §Р5: тримати ціль до sightRange × 1,2

        private readonly UnitData _data;
        private readonly Team _team;
        private ITargetable _target;
        private float _cooldown;        // ≤ 0 — можна бити; стартує з 0, тому перший удар одразу
        private float _retargetTimer;   // ≤ 0 — можна шукати нову ціль

        /// <summary>Поточна ціль або null.</summary>
        public ITargetable CurrentTarget => _target;

        public UnitCombat(UnitData data, Team team)
        {
            _data = data;
            _team = team;
        }

        /// <summary>Оцінка за крок: відпустити недійсну ціль, за таймером знайти нову, сказати, чи ціль у радіусі атаки.</summary>
        public CombatDecision Evaluate(Vector2 pos, float selfRadius, float dt)
        {
            _retargetTimer -= dt;
            if (_target != null && !IsHeld(pos, _target))
            {
                _target = null;
                _retargetTimer = 0f;                   // ціль втрачено — шукати вже наступного кроку
            }
            if (_target == null && _retargetTimer <= 0f)
            {
                _target = TargetSelector.FindBest(pos, _team, _data.targets, _data.sightRange, UnitRegistry.All);
                _retargetTimer = RetargetInterval;
            }
            return new CombatDecision
            {
                Target = _target,
                InRange = _target != null && TargetSelector.IsInAttackRange(pos, selfRadius, _target, _data.attackRange)
            };
        }

        /// <summary>Кулдаун: true — удар дозволено (кулдаун перезаряджено на attackInterval).</summary>
        public bool TryAttack(float dt)
        {
            _cooldown -= dt;
            if (_cooldown > 0f)
            {
                return false;
            }
            _cooldown = _data.attackInterval;
            return true;
        }

        // Ціль тримаємо, доки жива й не далі sightRange × 1,2 (до краю її тіла).
        private bool IsHeld(Vector2 pos, ITargetable target)
        {
            float edge = Vector2.Distance(pos, target.Position) - target.Radius;
            return target.IsAlive && edge <= _data.sightRange * HoldRangeFactor;
        }
    }
}
