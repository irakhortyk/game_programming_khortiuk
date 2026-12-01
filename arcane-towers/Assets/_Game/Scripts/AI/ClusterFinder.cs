// ============================================================
// Клас: ClusterFinder
// Відповідальність: пошук найкращого скупчення юнітів для заклинання по області: кожен юніт — кандидат у центр, рахуємо сусідів у радіусі (O(n²), n ≤ десятки).
//   Найкращий — з найбільшою сумарною ціною, за рівності — з більшою кількістю.
// Хто викликає / від чого залежить: ScoreBrain (E3-T3) — Вогняна куля в кластер ворогів, Лікування в групу своїх поранених. Лише UnitSnapshot + Vector2. ClusterFinderTests.
// Ключові правила GDD: §8 «використовує заклинання проти груп військ»; §Р6 — радіус Вогняної кулі 2,5.
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public static class ClusterFinder
    {
        /// <summary>false, якщо список порожній. Інакше center — позиція юніта з найкращим оточенням, count — скільки в radius (разом із ним), totalCost — їхня сумарна ціна.</summary>
        public static bool BestCluster(IReadOnlyList<UnitSnapshot> units, float radius, out Vector2 center, out int count, out float totalCost)
        {
            center = Vector2.zero;
            count = 0;
            totalCost = 0f;
            for (int i = 0; i < units.Count; i++)
            {
                Vector2 candidate = units[i].position;
                int n = 0;
                float cost = 0f;
                for (int j = 0; j < units.Count; j++)
                {
                    if (Vector2.Distance(units[j].position, candidate) <= radius)
                    {
                        n++;
                        cost += units[j].cost;
                    }
                }
                if (cost > totalCost || (cost == totalCost && n > count))
                {
                    center = candidate;
                    count = n;
                    totalCost = cost;
                }
            }
            return count > 0;
        }
    }
}
