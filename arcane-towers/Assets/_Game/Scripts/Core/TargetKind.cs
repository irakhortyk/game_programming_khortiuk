// ============================================================
// Клас: TargetKind / TargetMask / TargetMaskUtil
// Відповідальність: тип цілі (наземна, повітряна, споруда), маска дозволених цілей атакувальника та перевірка «чи можна атакувати».
// Хто викликає / від чого залежить: TargetSelector, UnitData, TowerData, тести TargetMaskTests. Залежностей немає.
// Ключові правила GDD: §Р5 — Воїн: Ground|Building; Лучник: усі; Голем: лише Building; Дрон: усі; Башта/фортеця: Ground|Air.
// ============================================================
using System;

namespace ArcaneTowers.Core
{
    public enum TargetKind
    {
        Ground,
        Air,
        Building
    }

    [Flags]
    public enum TargetMask
    {
        None = 0,
        Ground = 1,
        Air = 2,
        Building = 4,
        All = 7
    }

    public static class TargetMaskUtil
    {
        /// <summary>Чи дозволяє маска атакувальника ціль такого типу.</summary>
        public static bool Allows(TargetMask mask, TargetKind kind)
        {
            TargetMask bit = kind switch
            {
                TargetKind.Ground => TargetMask.Ground,
                TargetKind.Air => TargetMask.Air,
                _ => TargetMask.Building,
            };
            return (mask & bit) != 0;
        }
    }
}
