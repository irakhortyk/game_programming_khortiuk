// ============================================================
// Клас: CombatDecision
// Відповідальність: результат оцінки бою за крок: яка ціль (або null) і чи вона в радіусі атаки.
// Хто викликає / від чого залежить: повертає UnitCombat.Evaluate; читає Unit.Tick для переходів Moving ↔ Attacking.
// Ключові правила GDD: §Р5.
// ============================================================
using ArcaneTowers.Core;

namespace ArcaneTowers.Units
{
    public struct CombatDecision
    {
        public ITargetable Target;   // null — ворогів в огляді нема
        public bool InRange;         // true — можна бити, не рухаючись
    }
}
