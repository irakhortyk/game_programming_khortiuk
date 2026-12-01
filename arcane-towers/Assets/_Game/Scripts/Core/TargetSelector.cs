// ============================================================
// Клас: TargetSelector
// Відповідальність: чисте правило вибору цілі з §Р5 (найближча допустима ворожа ціль у радіусі виявлення) і перевірка дистанції атаки.
// Хто викликає / від чого залежить: UnitCombat і Tower передають кандидатів (UnitRegistry.All); TargetSelectorTests. Не звертається до
//   UnitRegistry і не використовує Physics2D — список приходить параметром, тому тести без глобального стану.
// Ключові правила GDD: §Р5 — відкинути своїх, мертвих і не з маски; відстань = між центрами − радіус цілі; далі за sightRange — відкинути;
//   найближчий, за рівності — менший InstanceId; нікого — null.
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public static class TargetSelector
    {
        /// <summary>Найближча допустима ворожа ціль у радіусі sightRange або null (§Р5).</summary>
        public static ITargetable FindBest(Vector2 from, Team selfTeam, TargetMask mask, float sightRange, IReadOnlyList<ITargetable> candidates)
        {
            ITargetable best = null;
            float bestDistance = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                ITargetable t = candidates[i];
                if (!IsAllowed(t, selfTeam, mask))
                {
                    continue;
                }
                float distance = DistanceToEdge(from, t);
                if (distance > sightRange)
                {
                    continue;
                }
                if (best == null || IsBetter(distance, t, bestDistance, best))
                {
                    best = t;
                    bestDistance = distance;
                }
            }
            return best;
        }

        /// <summary>Чи ціль у дистанції атаки: відстань між краями тіл (центри − обидва радіуси) ≤ attackRange.</summary>
        public static bool IsInAttackRange(Vector2 from, float selfRadius, ITargetable target, float attackRange)
        {
            return DistanceToEdge(from, target) - selfRadius <= attackRange;
        }

        // Крок 1 §Р5: свої, мертві та не з маски — не цілі.
        private static bool IsAllowed(ITargetable t, Team selfTeam, TargetMask mask)
        {
            return t != null && t.Team != selfTeam && t.IsAlive && TargetMaskUtil.Allows(mask, t.Kind);
        }

        // Відстань від точки до краю тіла цілі: між центрами мінус радіус цілі.
        private static float DistanceToEdge(Vector2 from, ITargetable t)
        {
            return Vector2.Distance(from, t.Position) - t.Radius;
        }

        // Крок 3 §Р5: ближчий перемагає; за (майже) рівної відстані — менший InstanceId. Рівність перевіряємо першою,
        // бо через float «рівні» відстані можуть відрізнятися на мільйонні частки.
        private static bool IsBetter(float distance, ITargetable t, float bestDistance, ITargetable best)
        {
            if (Mathf.Approximately(distance, bestDistance))
            {
                return t.InstanceId < best.InstanceId;
            }
            return distance < bestDistance;
        }
    }
}
