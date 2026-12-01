// ============================================================
// Клас: AtlasBuilder
// Відповідальність: створює кодом Sprite Atlas V2 (Art/Atlases/<Name>.spriteatlasv2) з папок-джерел: Units, Buildings, Tiles, UI, UIKenney, Vfx, VfxKenney.
//   Піксель-арт Tiny Swords і растрові Kenney — в окремих атласах, бо фільтр у атласа один (Point / Bilinear). Без обертання й
//   щільного пакування (uGUI 9-slice цього не терпить), без компресії, максимум 4096. Вмикає Sprite Packer Mode = Sprite Atlas V2.
//   E8-T2: світові атласи (Units, Buildings, World, Vfx) — з mipmap і padding 8 (щоб рівні 1–2 не тягнули сусідні спрайти); UI — без mipmap, padding 4.
//   Тайли землі, води й мостів НЕ в атласі: тайлмап бере їх з аркушів, де тайли вирівняні по 64 px, тому mipmap там без швів між тайлами.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build Atlases або ArenaBootstrapper.BuildArena. Потребує імпортованих спрайтів (E4-T2) і
//   іконок карт (E4-T8). Лише Editor. AtlasTests.
// Ключові правила GDD: §Р9 — атласи для спрайтів; §10 — менше draw call-ів у бою.
// ============================================================
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace ArcaneTowers.Editor
{
    public static class AtlasBuilder
    {
        public const string AtlasRoot = "Assets/_Game/Art/Atlases";
        private const int Padding = 4;
        private const int MipPadding = 8;
        private const int MaxSize = 4096;
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        private const string KenneyUi = "Assets/ThirdParty/Kenney_UIPack/PNG/";
        private const string KenneyVfx = "Assets/ThirdParty/Kenney_ParticlePack/PNG (Transparent)/";

        private struct AtlasSpec
        {
            public string Name;
            public FilterMode Filter;
            public bool Mipmaps;
            public string[] Sources;   // папки або окремі PNG
            public AtlasSpec(string name, FilterMode filter, bool mipmaps, params string[] sources) { Name = name; Filter = filter; Mipmaps = mipmaps; Sources = sources; }
        }

        private static readonly AtlasSpec[] Specs =
        {
            new AtlasSpec("Units", FilterMode.Point, true, Ts + "Factions/Knights/Troops/Warrior/Blue", Ts + "Factions/Knights/Troops/Warrior/Red",
                Ts + "Factions/Knights/Troops/Archer/Blue", Ts + "Factions/Knights/Troops/Archer/Red", Ts + "Factions/Knights/Troops/Dead",
                Ts + "Factions/Knights/Troops/Archer/Arrow", PixelDroneBuilder.Root, StoneGolemBuilder.Root, SpearmanSheetBuilder.Root),   // E8-T9: піксельний Дрон замість растрового кажана
            new AtlasSpec("Buildings", FilterMode.Point, true, Ts + "Factions/Knights/Buildings/Tower", Ts + "Factions/Knights/Buildings/Castle",
                Ts + "Factions/Knights/Buildings/House", Ts + "Resources/Gold Mine"),
            new AtlasSpec("World", FilterMode.Point, true, Ts + "Terrain/Water/Foam", Ts + "Terrain/Water/Rocks", Ts + "Deco", Ts + "Resources/Trees",
                Ts + "Resources/Sheep/HappySheep_Idle.png"),
            new AtlasSpec("UI", FilterMode.Point, false, Ts + "UI/Banners", Ts + "UI/Buttons", Ts + "UI/Ribbons", CardIconBuilder.IconsRoot),
            new AtlasSpec("UIKenney", FilterMode.Bilinear, false, KenneyUi + "Grey/Default", KenneyUi + "Blue/Default", KenneyUi + "Red/Default", KenneyUi + "Yellow/Default"),
            new AtlasSpec("Vfx", FilterMode.Point, true, Ts + "Effects/Explosion", Ts + "Effects/Fire"),
            new AtlasSpec("VfxKenney", FilterMode.Bilinear, false, KenneyVfx + "circle_05.png", KenneyVfx + "smoke_04.png", KenneyVfx + "smoke_06.png",
                KenneyVfx + "dirt_02.png", KenneyVfx + "symbol_01.png"),
        };

        /// <summary>Назви атласів (для тестів і документації).</summary>
        public static string[] Names
        {
            get
            {
                var names = new string[Specs.Length];
                for (int i = 0; i < Specs.Length; i++) names[i] = Specs[i].Name;
                return names;
            }
        }

        /// <summary>Чи має атлас mipmap (світовий піксель-арт, E8-T2); для тестів.</summary>
        public static bool HasMipmaps(string name)
        {
            foreach (AtlasSpec spec in Specs)
            {
                if (spec.Name == name) return spec.Mipmaps;
            }
            throw new System.ArgumentException("AtlasBuilder: немає атласа " + name);
        }

        public static string PathOf(string name)
        {
            return AtlasRoot + "/" + name + ".spriteatlasv2";
        }

        [MenuItem("Tools/Arcane Towers/Build Atlases")]
        public static void BuildAllMenu()
        {
            Debug.Log("AtlasBuilder: " + BuildAll() + " атласів у " + AtlasRoot);
        }

        /// <summary>Перестворює всі атласи (джерела, налаштування) і вмикає Sprite Atlas V2. Повертає кількість.</summary>
        public static int BuildAll()
        {
            UnitAnimationGenerator.EnsureFolder(AtlasRoot);
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            {
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            }
            foreach (AtlasSpec spec in Specs)
            {
                Build(spec);
            }
            DeleteStale();
            AssetDatabase.SaveAssets();
            return Specs.Length;
        }

        // Атласи, яких більше нема в Specs (E8-T2: Tiles → World), видаляються — інакше старий атлас і далі пакує тайли землі без mipmap.
        private static void DeleteStale()
        {
            var keep = new HashSet<string>(Names);
            foreach (string guid in AssetDatabase.FindAssets("t:SpriteAtlas", new[] { AtlasRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(System.IO.Path.GetFileNameWithoutExtension(path)))
                {
                    AssetDatabase.DeleteAsset(path);
                    Debug.Log("AtlasBuilder: видалено застарілий " + path);
                }
            }
        }

        private static void Build(AtlasSpec spec)
        {
            string path = PathOf(spec.Name);
            var objects = new List<Object>();
            foreach (string source in spec.Sources)
            {
                var obj = AssetDatabase.LoadAssetAtPath<Object>(source);
                if (obj == null) throw new System.InvalidOperationException("AtlasBuilder: немає джерела " + source);
                objects.Add(obj);
            }
            var asset = new SpriteAtlasAsset();
            asset.Add(objects.ToArray());
            SpriteAtlasAsset.Save(asset, path);
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer == null) throw new System.InvalidOperationException("AtlasBuilder: не SpriteAtlasImporter — " + path);
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            packing.padding = spec.Mipmaps ? MipPadding : Padding;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            importer.packingSettings = packing;
            SpriteAtlasTextureSettings texture = importer.textureSettings;
            texture.filterMode = spec.Filter;
            texture.generateMipMaps = spec.Mipmaps;
            texture.sRGB = true;
            importer.textureSettings = texture;
            importer.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                maxTextureSize = MaxSize,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Uncompressed,
            });
            importer.includeInBuild = true;
            importer.SaveAndReimport();
        }
    }
}
