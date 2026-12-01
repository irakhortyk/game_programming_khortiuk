// ============================================================
// Клас: VfxBuilder
// Відповідальність: створює кодом дев'ять префабів ефектів Prefabs/Vfx/Vfx_*.prefab (описи — VfxPresets, хелпери — ParticleKit) і заповнює
//   Data/Vfx/VfxLibrary.asset посиланнями. Кадри вибуху й вогню бере з нарізаних аркушів Tiny Swords (SliceConfig: Explosion, Fire). Ідемпотентно.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build VFX або ArenaBootstrapper.BuildArena (перед створенням сцени, бо робить тимчасові
//   об'єкти). Потребує SliceConfig і нарізаних спрайтів (E4-T2). Лише Editor.
// Ключові правила GDD: §10 — ефекти пострілів, влучань, заклинань, руйнування споруд.
// ============================================================
using ArcaneTowers.Vfx;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class VfxBuilder
    {
        public const string PrefabsRoot = "Assets/_Game/Prefabs/Vfx";
        public const string LibraryPath = "Assets/_Game/Data/Vfx/VfxLibrary.asset";

        [MenuItem("Tools/Arcane Towers/Build VFX")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("VfxBuilder: 9 префабів у " + PrefabsRoot + ", бібліотека " + LibraryPath);
        }

        /// <summary>Перебудовує всі префаби ефектів і повертає заповнену бібліотеку.</summary>
        public static VfxLibrary BuildAll()
        {
            UnitAnimationGenerator.EnsureFolder(PrefabsRoot);
            UnitAnimationGenerator.EnsureFolder("Assets/_Game/Data/Vfx");
            var config = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            if (config == null) throw new System.InvalidOperationException("Немає " + SliceConfig.AssetPath + " — спершу Create Slice Config і Slice All");
            Sprite[] explosion = UnitAnimationGenerator.RowSprites(config, "Explosion", "Explosion");
            Sprite[] fire = UnitAnimationGenerator.RowSprites(config, "Fire", "Fire");

            var library = AssetDatabase.LoadAssetAtPath<VfxLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<VfxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            library.meleeHit = Save(VfxPresets.MeleeHit());
            library.projectileHit = Save(VfxPresets.ProjectileHit());
            library.arrowTrail = Save(VfxPresets.ArrowTrail());
            library.fireballProjectile = Save(VfxPresets.FireballProjectile(fire));
            library.fireballExplosion = Save(VfxPresets.FireballExplosion(explosion));
            library.heal = Save(VfxPresets.Heal());
            library.towerDestroyed = Save(VfxPresets.TowerDestroyed(explosion));
            library.deploy = Save(VfxPresets.Deploy());
            library.unitDeath = Save(VfxPresets.UnitDeath());
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        // Тимчасовий об'єкт сцени → префаб із тим самим іменем; об'єкт прибирається.
        private static GameObject Save(GameObject go)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsRoot + "/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
