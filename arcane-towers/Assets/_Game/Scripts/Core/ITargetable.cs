// ============================================================
// Клас: ITargetable
// Відповідальність: спільний «паспорт» усього, у що можна цілитись: юніти та споруди.
// Хто викликає / від чого залежить: UnitRegistry зберігає ITargetable; TargetSelector читає Team/Kind/Position/Radius/IsAlive; атакувальники викликають TakeDamage, SpellCaster — Heal.
// Ключові правила GDD: §Р5 — відстань рахується між центрами мінус Radius цілі; за рівності відстаней перемагає менший InstanceId.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Core
{
    public interface ITargetable
    {
        int InstanceId { get; }
        Team Team { get; }
        TargetKind Kind { get; }
        Vector2 Position { get; }
        float Radius { get; }
        bool IsAlive { get; }

        /// <summary>Отримати шкоду (amount > 0).</summary>
        void TakeDamage(float amount);

        /// <summary>Відновити HP (amount > 0): лише живим, не вище максимуму.</summary>
        void Heal(float amount);
    }
}
