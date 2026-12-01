// ============================================================
// Клас: VfxLibrary
// Відповідальність: ScriptableObject-довідник префабів ефектів (ParticleSystem) і лімітів: удар, влучання, слід стріли, куля в польоті, вибух кулі,
//   лікування, руйнування споруди, поява, смерть. Лише дані.
// Хто викликає / від чого залежить: VfxBuilder створює/заповнює Data/Vfx/VfxLibrary.asset; VfxManager читає; UnitFactory бере arrowTrail через бутстрапер.
// Ключові правила GDD: §10 — ефекти пострілів, влучань, заклинань, руйнування; тікет E4-T7 — не більше 40 активних ефектів.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    [CreateAssetMenu(menuName = "Arcane Towers/Vfx Library", fileName = "VfxLibrary")]
    public class VfxLibrary : ScriptableObject
    {
        [Header("Бій")]
        public GameObject meleeHit;            // іскри при ближньому ударі (ціль)
        public GameObject projectileHit;       // іскри при влучанні снаряда / пострілі башти
        public GameObject arrowTrail;          // слід на снаряді (дочірній об'єкт)

        [Header("Заклинання")]
        public GameObject fireballProjectile;  // куля летить зверху протягом SpellData.delay
        public GameObject fireballExplosion;   // спалах + дим у точці
        public GameObject heal;                // зелені серця знизу вгору по колу

        [Header("Споруди та юніти")]
        public GameObject towerDestroyed;      // вибух + дим + уламки
        public GameObject deploy;              // пил при появі юніта
        public GameObject unitDeath;           // хмарка при смерті

        [Header("Ліміти")]
        public int maxActive = 40;             // старіші за ліміт не створюються (тікет E4-T7)
        public float fireballDropHeight = 6f;  // з якої висоти над точкою падає куля, тайлів
    }
}
