// ============================================================
// Клас: ParticleKit
// Відповідальність: короткі хелпери для налаштування ParticleSystem кодом (без Inspector-а): нова система зі спрайтами (TextureSheetAnimation у режимі
//   Sprites, матеріал URP Sprite-Unlit-Default, шар Vfx), burst, коло-емітер, швидкість, згасання, зростання, гравітація, випадковий поворот,
//   завантаження спрайтів Kenney Particle Pack. Усі спрайти однієї системи мають бути з однієї текстури (вимога Unity для режиму Sprites).
// Хто викликає / від чого залежить: VfxPresets (описи ефектів), VfxBuilder. Лише Editor.
// Ключові правила GDD: §10 — ефекти в одному стилі (Kenney Particle Pack + кадри Tiny Swords).
// ============================================================
using ArcaneTowers.Core;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class ParticleKit
    {
        public const string SpriteUnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string KenneyFolder = "Assets/ThirdParty/Kenney_ParticlePack/PNG (Transparent)/";

        /// <summary>Нова система на об'єкті: без циклу, грає при появі, емісія лише burst-ами, без форми, світовий простір; кадри — зі спрайтів.</summary>
        public static ParticleSystem System(GameObject go, float duration, float lifetime, float size, Color color, Sprite[] frames, int order = 0)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = lifetime;
            main.startSize = size;
            main.startSpeed = 0f;
            main.startColor = color;
            main.gravityModifier = 0f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            foreach (Sprite s in frames) sheet.AddSprite(s);
            sheet.cycleCount = 1;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitPath);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerName = SortingLayerNames.Vfx;
            renderer.sortingOrder = order;
            return ps;
        }

        public static void Burst(ParticleSystem ps, int count)
        {
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        /// <summary>Коло радіуса radius (заповнене), частинки летять від центру зі швидкістю speed.</summary>
        public static void Circle(ParticleSystem ps, float radius, float speed)
        {
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            ParticleSystem.MainModule main = ps.main;
            main.startSpeed = speed;
        }

        public static void Velocity(ParticleSystem ps, float x, float y)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = x;
            velocity.y = y;
            velocity.z = 0f;
        }

        /// <summary>Альфа 1 до 60 % життя, далі лінійно до 0.</summary>
        public static void FadeOut(ParticleSystem ps)
        {
            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }

        public static void Grow(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        public static void RandomSize(ParticleSystem ps, float min, float max)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(min, max);
        }

        public static void Gravity(ParticleSystem ps, float gravity)
        {
            ParticleSystem.MainModule main = ps.main;
            main.gravityModifier = gravity;
        }

        public static void RandomRotation(ParticleSystem ps)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        }

        public static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = Vector3.zero;
            return go;
        }

        /// <summary>Спрайт Kenney Particle Pack за іменем файлу (circle_05, smoke_04, dirt_02, symbol_01…).</summary>
        public static Sprite[] Kenney(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KenneyFolder + name + ".png");
            if (sprite == null) throw new System.InvalidOperationException("Немає спрайта Kenney " + name);
            return new[] { sprite };
        }
    }
}
