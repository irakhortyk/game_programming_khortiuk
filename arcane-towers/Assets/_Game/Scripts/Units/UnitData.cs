// ============================================================
// Клас: UnitData
// Відповідальність: параметри одного типу війська (ScriptableObject). Жодної логіки — лише дані.
// Хто викликає / від чого залежить: Unit/UnitCombat/UnitMovement читають; CardData посилається; DefaultDataCreator створює «насіння».
// Ключові правила GDD: §Р6 — таблиця балансу; §Р5 — kind (Ground/Air) і targets.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Units
{
    [CreateAssetMenu(menuName = "Arcane Towers/Unit Data", fileName = "NewUnitData")]
    public class UnitData : ScriptableObject
    {
        [Header("Опис")]
        public string displayName;
        public TargetKind kind;            // Ground або Air (Building для юніта не використовується)

        [Header("Бій (§Р6)")]
        public float maxHp;
        public float damage;
        public float attackInterval;       // секунд між ударами
        public float attackRange;          // тайлів, від краю атакувальника до краю цілі
        public float sightRange;           // радіус виявлення цілі
        public float moveSpeed;            // тайлів за секунду
        public float bodyRadius;           // «товщина» юніта для відстаней
        public TargetMask targets;         // кого має право атакувати

        [Header("Снаряд")]
        public bool isRanged;              // false — удар миттєвий, true — летить снаряд
        public float projectileSpeed;      // тайлів за секунду, лише для isRanged

        [Header("Вигляд (E4-T3: ставить UnitPrefabBuilder; null — сірий квадрат)")]
        public GameObject visualPrefabPlayer;   // Prefabs/Units/<Unit>_Player.prefab
        public GameObject visualPrefabEnemy;    // Prefabs/Units/<Unit>_Enemy.prefab

        [Header("Параметри вигляду (E4-T6; читає UnitPrefabBuilder при генерації префабів)")]
        public float visualScale = 1f;          // масштаб Body (Воїн 1,0; Лучник 0,9; Голем 1,7; Дрон 0,8)
        public float visualHeight;              // підйом Body над точкою логіки, тайлів (Дрон 0,6; наземні 0)
        public Color tintPlayer = Color.white;  // колір Body гравця (синя фракція паку → білий)
        public Color tintEnemy = Color.white;   // колір Body ворога: де червоної версії немає (Дрон) — червонуватий
    }
}
