// ============================================================
// Клас: VfxTests
// Відповідальність: перевіряє E4-T7: VfxLibrary.asset заповнена дев'ятьма префабами з ParticleSystem на шарі Vfx; VfxManager створює ефект на подію
//   і не перевищує maxActive; GameEvents.ProjectileHit піднімається при влучанні снаряда.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). FakeTarget, BattleLoop на тимчасовому об'єкті; GameEvents.ClearAll у TearDown.
// Ключові правила GDD: §10; §Р3 — логіка не знає про VFX (менеджер лише слухає події).
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using ArcaneTowers.Vfx;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class VfxTests
    {
        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            UnitRegistry.Clear();
        }

        [Test]
        public void Library_HasNinePrefabs_OnVfxLayer()
        {
            var lib = AssetDatabase.LoadAssetAtPath<VfxLibrary>("Assets/_Game/Data/Vfx/VfxLibrary.asset");
            Assert.IsNotNull(lib, "немає VfxLibrary.asset — Tools → Arcane Towers → Build VFX");
            GameObject[] prefabs = { lib.meleeHit, lib.projectileHit, lib.arrowTrail, lib.fireballProjectile, lib.fireballExplosion, lib.heal, lib.towerDestroyed, lib.deploy, lib.unitDeath };
            foreach (GameObject prefab in prefabs)
            {
                Assert.IsNotNull(prefab, "порожнє поле бібліотеки");
                var renderer = prefab.GetComponentInChildren<ParticleSystemRenderer>(true);
                Assert.IsNotNull(renderer, prefab.name + " без ParticleSystem");
                Assert.AreEqual(SortingLayerNames.Vfx, renderer.sortingLayerName, prefab.name + " шар");
                Assert.IsNotNull(renderer.sharedMaterial, prefab.name + " матеріал");
            }
            Assert.AreEqual(40, lib.maxActive);
        }

        [Test]
        public void Manager_SpawnsOnEvent_AndRespectsMaxActive()
        {
            GameEvents.ClearAll();
            var lib = ScriptableObject.CreateInstance<VfxLibrary>();
            lib.maxActive = 3;
            var dummy = new GameObject("Dummy");
            dummy.AddComponent<ParticleSystem>();
            lib.deploy = dummy;
            var go = new GameObject("VfxManager");
            VfxManager manager = go.AddComponent<VfxManager>();
            manager.Setup(lib);
            manager.Init();

            for (int i = 0; i < 5; i++)
                GameEvents.RaiseUnitSpawned(new FakeTarget(i, Team.Player, TargetKind.Ground, Vector2.zero));

            Assert.AreEqual(3, manager.ActiveCount, "понад maxActive ефекти не створюються");
            Assert.AreEqual(3, go.transform.childCount, "ефекти — дочірні об'єкти менеджера");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(dummy);
            Object.DestroyImmediate(lib);
        }

        [Test]
        public void Projectile_RaisesProjectileHit_OnImpact()
        {
            GameEvents.ClearAll();
            var loopGo = new GameObject("Loop");
            var loop = loopGo.AddComponent<BattleLoop>();
            var target = new FakeTarget(1, Team.Enemy, TargetKind.Ground, new Vector2(0f, 1f), 0.3f);
            int hits = 0;
            Vector2 hitPoint = Vector2.zero;
            GameEvents.ProjectileHit += (point, t) => { hits++; hitPoint = point; };

            Projectile p = Projectile.Create(target, Vector2.zero, 10f, 10f, loop);
            p.Tick(0.5f);   // 5 т за крок — долітає

            Assert.AreEqual(1, hits);
            Assert.IsTrue(p.IsDone);
            Assert.Less(Vector2.Distance(hitPoint, target.Position), 0.6f);
            Object.DestroyImmediate(p.gameObject);
            Object.DestroyImmediate(loopGo);
        }
    }
}
