// ============================================================
// Клас: TowerData
// Відповідальність: параметри споруди — башти або фортеці (ScriptableObject). Лише дані.
// Хто викликає / від чого залежить: Tower читає; ArenaBootstrapper ставить на сцену; DefaultDataCreator створює «насіння».
// Ключові правила GDD: §Р6 — Башта 1500 HP / 90 / 0,8 с / 7,5; Фортеця 3000 / 110 / 1,0 с / 7,0; §Р5 — цілі Ground|Air.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Buildings
{
    [CreateAssetMenu(menuName = "Arcane Towers/Tower Data", fileName = "NewTowerData")]
    public class TowerData : ScriptableObject
    {
        [Header("Опис")]
        public string displayName;
        public bool isFortress;            // true — головна фортеця, її знищення завершує матч

        [Header("Бій (§Р6)")]
        public float maxHp;
        public float damage;
        public float attackInterval;
        public float attackRange;
        public float bodyRadius;
        public TargetMask targets;

        [Header("Вигляд (E4-T5; ставить DefaultDataCreator)")]
        public Sprite spritePlayer;        // ціла споруда гравця (Tiny Swords Blue)
        public Sprite spriteEnemy;         // ціла споруда ворога (Red)
        public Sprite spriteDestroyed;     // руїни, спільні для команд
        public float visualScale = 1f;     // масштаб спрайта (PPU 64 → 1 px = 1/64 тайла)
    }
}
