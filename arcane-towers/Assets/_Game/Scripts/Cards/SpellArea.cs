// ============================================================
// Клас: SpellArea
// Відповідальність: чиста статична вибірка цілей у радіусі від точки: живі, за потреби лише однієї команди, з/без споруд; відстань рахується до краю цілі (мінус Radius).
// Хто викликає / від чого залежить: SpellCaster при спрацюванні заклинання (передає UnitRegistry.All); ШІ (E3-T2) — оцінка скупчень. SpellAreaTests.
// Ключові правила GDD: §Р6 — Вогняна куля радіус 2,5 (вороги, юніти + споруди), Лікування радіус 3,0 (лише свої юніти).
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Cards
{
    public static class SpellArea
    {
        /// <summary>Усі живі цілі, чий край у межах radius від center. onlyTeam = null — будь-яка команда; includeBuildings = false відкидає Building.</summary>
        public static List<ITargetable> CollectInRadius(Vector2 center, float radius, Team? onlyTeam, bool includeBuildings, IReadOnlyList<ITargetable> all)
        {
            var result = new List<ITargetable>();
            for (int i = 0; i < all.Count; i++)
            {
                ITargetable t = all[i];
                if (!t.IsAlive)
                {
                    continue;
                }
                if (onlyTeam.HasValue && t.Team != onlyTeam.Value)
                {
                    continue;
                }
                if (!includeBuildings && t.Kind == TargetKind.Building)
                {
                    continue;
                }
                if (Vector2.Distance(center, t.Position) - t.Radius > radius)
                {
                    continue;
                }
                result.Add(t);
            }
            return result;
        }
    }
}
