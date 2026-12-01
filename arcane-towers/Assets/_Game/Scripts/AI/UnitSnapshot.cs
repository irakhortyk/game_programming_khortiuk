// ============================================================
// Клас: UnitSnapshot
// Відповідальність: знімок одного юніта для ШІ: позиція, тип (Ground/Air), HP, максимум HP і ціна карти, з якої він з'явився. Лише дані.
// Хто викликає / від чого залежить: AIContext.Build створює з Unit (ціна — з CardData обох колод); мозки/оцінки (ThreatEvaluator, ClusterFinder) читають.
// Ключові правила GDD: §8 — оцінка загрози через ціну та HP юнітів.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public struct UnitSnapshot
    {
        public Vector2 position;
        public TargetKind kind;
        public float hp;
        public float maxHp;
        public int cost;

        public float HpFraction => maxHp > 0f ? hp / maxHp : 0f;

        /// <summary>Знімок живого юніта; ціна з таблиці UnitData → cost (невідомий тип → 0).</summary>
        public static UnitSnapshot From(Unit unit, Dictionary<UnitData, int> costs)
        {
            costs.TryGetValue(unit.Data, out int cost);
            return new UnitSnapshot
            {
                position = unit.Position,
                kind = unit.Kind,
                hp = unit.Health.Current,
                maxHp = unit.Health.Max,
                cost = cost
            };
        }
    }
}
