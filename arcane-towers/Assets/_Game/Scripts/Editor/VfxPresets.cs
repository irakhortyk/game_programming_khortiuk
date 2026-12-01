// ============================================================
// Клас: VfxPresets
// Відповідальність: описи дев'яти ефектів кодом (ParticleKit): іскри удару/влучання, слід стріли, куля вогню (кадри Fire), вибух кулі (кадри
//   Explosions + дим), лікування (зелені серця по колу радіуса 3), руйнування споруди (вибух + дим 2 с + уламки), пил появи, хмарка смерті.
//   Кожен метод повертає тимчасовий GameObject у сцені; VfxBuilder зберігає його як префаб.
// Хто викликає / від чого залежить: VfxBuilder.BuildAll. Спрайти — Kenney Particle Pack і нарізані аркуші Tiny Swords (через SliceConfig). Лише Editor.
// Ключові правила GDD: §Р6 — радіуси кулі 2,5 і лікування 3,0; §10 — ефекти пострілів, влучань, заклинань, руйнування.
// ============================================================
using ArcaneTowers.UI;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class VfxPresets
    {
        // E8-T4: кольори — з арт-біблії (GamePalette): іскри золоті, дим теплий темний (не сірий), пил — пісок доріг.
        private static readonly Color Spark = GamePalette.Gold;
        private static readonly Color HitSpark = GamePalette.Foam;
        private static readonly Color Smoke = Ash(0.75f);   // E8-T9: попіл (чорнило + пергамент) — на траві не зеленіє, як темне дерево з альфою
        private static readonly Color Dust = new Color(GamePalette.Path.r, GamePalette.Path.g, GamePalette.Path.b, 0.9f);
        private static readonly Color Debris = GamePalette.WoodDark;
        private static readonly Color HealGreen = GamePalette.Heal;
        private static readonly Color DeathPuff = new Color(GamePalette.Foam.r, GamePalette.Foam.g, GamePalette.Foam.b, 0.8f);
        private static readonly Color Ember = new Color(1f, 0.55f, 0.2f);                 // жар вибуху — відтінок Fire.png Tiny Swords

        private static Color Ash(float alpha)
        {
            Color c = Color.Lerp(GamePalette.Ink, GamePalette.Parchment, 0.55f);
            c.a = alpha;
            return c;
        }

        public static GameObject MeleeHit()
        {
            var go = new GameObject("Vfx_MeleeHit");
            ParticleSystem ps = ParticleKit.System(go, 0.3f, 0.3f, 0.25f, Spark, ParticleKit.Kenney("circle_05"));
            ParticleKit.Burst(ps, 8);
            ParticleKit.Circle(ps, 0.1f, 3.5f);
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 1f, 0.2f);
            return go;
        }

        public static GameObject ProjectileHit()
        {
            var go = new GameObject("Vfx_ProjectileHit");
            ParticleSystem ps = ParticleKit.System(go, 0.25f, 0.25f, 0.25f, HitSpark, ParticleKit.Kenney("circle_05"));
            ParticleKit.Burst(ps, 6);
            ParticleKit.Circle(ps, 0.05f, 2.5f);
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 1f, 0.3f);
            return go;
        }

        /// <summary>Слід: цикл, емісія за пройденою відстанню (дочірній об'єкт снаряда, світовий простір).</summary>
        public static GameObject ArrowTrail()
        {
            var go = new GameObject("Vfx_ArrowTrail");
            ParticleSystem ps = ParticleKit.System(go, 1f, 0.3f, 0.12f, new Color(GamePalette.Foam.r, GamePalette.Foam.g, GamePalette.Foam.b, 0.8f), ParticleKit.Kenney("circle_05"));
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverDistance = 10f;
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 1f, 0.2f);
            return go;
        }

        /// <summary>Куля летить зверху: кадри Fire, lifetime і швидкість падіння VfxManager підлаштує під SpellData.delay.</summary>
        public static GameObject FireballProjectile(Sprite[] fireFrames)
        {
            var go = new GameObject("Vfx_Fireball_Projectile");
            ParticleSystem ps = ParticleKit.System(go, 0.6f, 0.6f, 1.4f, Color.white, fireFrames, 1);
            ParticleKit.Burst(ps, 1);
            ParticleKit.Velocity(ps, 0f, -10f);
            ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
            sheet.cycleCount = 2;   // полум'я миготить двічі за політ
            return go;
        }

        /// <summary>Спалах (кадри Explosions, діаметр = 2 × радіус 2,5) + дим.</summary>
        public static GameObject FireballExplosion(Sprite[] explosionFrames)
        {
            var go = new GameObject("Vfx_Fireball_Explosion");
            ParticleSystem flash = ParticleKit.System(go, 0.6f, 0.6f, 6f, Color.white, explosionFrames, 1);   // E8-T4: 5 → 6 тайлів, помітніший
            ParticleKit.Burst(flash, 1);
            ParticleSystem embers = ParticleKit.System(ParticleKit.Child(go, "Embers"), 0.7f, 0.7f, 0.3f, Ember, ParticleKit.Kenney("circle_05"));
            ParticleKit.Burst(embers, 24);                                                                     // E8-T4: розліт жару
            ParticleKit.Circle(embers, 0.5f, 6f);
            ParticleKit.FadeOut(embers);
            ParticleKit.Grow(embers, 1f, 0.2f);
            ParticleSystem smoke = ParticleKit.System(ParticleKit.Child(go, "Smoke"), 1.2f, 1.2f, 1f, Smoke, new[] { ShapeSprites.Puff() });
            ParticleKit.Burst(smoke, 12);
            ParticleKit.RandomSize(smoke, 0.8f, 1.5f);
            ParticleKit.Circle(smoke, 2.0f, 1.0f);
            ParticleKit.FadeOut(smoke);
            ParticleKit.Grow(smoke, 0.6f, 1.4f);
            ParticleKit.RandomRotation(smoke);
            return go;
        }

        /// <summary>Зелені серця по колу радіуса 3, пливуть угору 1 с.</summary>
        public static GameObject Heal()
        {
            var go = new GameObject("Vfx_Heal");
            ParticleSystem ps = ParticleKit.System(go, 1f, 1f, 0.6f, HealGreen, new[] { ShapeSprites.PixelHeart() });   // E8-T9: піксельне серце
            ParticleKit.Burst(ps, 30);
            ParticleKit.Circle(ps, 3f, 0f);
            ParticleKit.Velocity(ps, 0f, 1.5f);
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 0.6f, 1f);
            return go;
        }

        /// <summary>Вибух Tiny Swords + дим 2 с + уламки з гравітацією.</summary>
        public static GameObject TowerDestroyed(Sprite[] explosionFrames)
        {
            var go = new GameObject("Vfx_TowerDestroyed");
            ParticleSystem flash = ParticleKit.System(go, 0.7f, 0.7f, 4f, Color.white, explosionFrames, 1);
            ParticleKit.Burst(flash, 1);
            ParticleSystem smoke = ParticleKit.System(ParticleKit.Child(go, "Smoke"), 1.4f, 1.4f, 1.2f, Smoke, new[] { ShapeSprites.Puff() });
            ParticleKit.Burst(smoke, 15);
            ParticleKit.RandomSize(smoke, 1.0f, 1.8f);
            ParticleKit.Circle(smoke, 1.2f, 0.8f);
            ParticleKit.Velocity(smoke, 0f, 0.6f);
            ParticleKit.FadeOut(smoke);
            ParticleKit.Grow(smoke, 0.6f, 1.5f);
            ParticleKit.RandomRotation(smoke);
            ParticleSystem debris = ParticleKit.System(ParticleKit.Child(go, "Debris"), 1.5f, 1.2f, 0.3f, Debris, ParticleKit.Kenney("dirt_02"));
            ParticleKit.Burst(debris, 12);
            ParticleKit.RandomSize(debris, 0.2f, 0.4f);
            ParticleKit.Circle(debris, 0.5f, 5f);
            ParticleKit.Gravity(debris, 2.5f);
            ParticleKit.FadeOut(debris);
            ParticleKit.RandomRotation(debris);
            return go;
        }

        public static GameObject Deploy()
        {
            var go = new GameObject("Vfx_Deploy");
            ParticleSystem ps = ParticleKit.System(go, 0.4f, 0.4f, 0.3f, Dust, new[] { ShapeSprites.Puff() });
            ParticleKit.Burst(ps, 8);
            ParticleKit.Circle(ps, 0.3f, 1.5f);
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 0.5f, 1.2f);
            return go;
        }

        public static GameObject UnitDeath()
        {
            var go = new GameObject("Vfx_UnitDeath");
            ParticleSystem ps = ParticleKit.System(go, 0.5f, 0.5f, 0.4f, DeathPuff, new[] { ShapeSprites.Puff() });
            ParticleKit.Burst(ps, 6);
            ParticleKit.Circle(ps, 0.2f, 1.2f);
            ParticleKit.FadeOut(ps);
            ParticleKit.Grow(ps, 0.6f, 1.3f);
            return go;
        }
    }
}
