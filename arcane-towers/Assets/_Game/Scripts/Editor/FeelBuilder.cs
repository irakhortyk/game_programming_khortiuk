// ============================================================
// Клас: FeelBuilder
// Відповідальність: «відчуття бою» в сцені (E8-T4): створює/завантажує Data/Vfx/FeelSettings.asset і додає відгуки вигляду — DamageNumbers на Systems,
//   CameraShake на камеру, DeployPreview (привиди, коло заклинання, хрестик) під курсором, пульс зон, тремтіння карток при відмові, тіні під
//   спорудами й SpriteFeedback (спалах удару) на кожну споруду; передає посилання в ArenaInstaller.SetupFeel. Нічого з цього не впливає на логіку.
// Хто викликає / від чого залежить: ArenaBootstrapper.CreateSystems (одним викликом AddToScene); UnitPrefabBuilder бере звідси FeelSettings і кільце.
//   TmpSetup (HeadFont + обведення), Kenney UI (хрестик), ShapeSprites (коло, диск, маркери цілей; E8-T7), матеріал-силует контуру привида, Tiny Swords Shadows.png. Лише Editor.
// Ключові правила GDD: §10 — видимий відгук ≤ 100 мс; логіка не знає про вигляд (§Р3).
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using ArcaneTowers.Vfx;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class FeelBuilder
    {
        public const string SettingsPath = "Assets/_Game/Data/Vfx/FeelSettings.asset";
        private const string CrossPath = "Assets/ThirdParty/Kenney_UIPack/PNG/Grey/Default/icon_outline_cross.png";
        public const string ShadowPath = "Assets/ThirdParty/TinySwords_CC0/Terrain/Ground/Shadows.png";
        private const int Ghosts = 4;                 // з запасом: найбільша карта спавнить 3 юніти
        private const float CrossSize = 1.6f;         // тайлів (E8-T7: було 1,2 — хрестик губився)
        private const int Markers = 12;               // маркерів цілей заклинання (більше в радіусі майже не буває)
        private const string SilhouetteShader = "GUI/Text Shader";   // вбудований: колір вершини × альфа текстури — суцільний силует для контуру
        private const int PreviewOrder = 50;          // шар Units: над юнітами, під снарядами/ефектами
        private static readonly Vector2 TowerShadow = new Vector2(2.2f, 0.9f);     // еліпс під баштою (тайлів)
        private static readonly Vector2 FortressShadow = new Vector2(3.6f, 1.3f);

        /// <summary>FeelSettings.asset (значення за замовчуванням з класу); існує — повертає наявний.</summary>
        public static FeelSettings CreateOrLoad()
        {
            var feel = AssetDatabase.LoadAssetAtPath<FeelSettings>(SettingsPath);
            if (feel != null)
            {
                return feel;
            }
            feel = ScriptableObject.CreateInstance<FeelSettings>();
            AssetDatabase.CreateAsset(feel, SettingsPath);
            AssetDatabase.SaveAssets();
            return feel;
        }

        /// <summary>Усі відгуки вигляду в сцені; installer отримує посилання на ті, кому потрібен Init після GameEvents.ClearAll.</summary>
        public static void AddToScene(GameObject systems, Camera camera, PlayerInputController input, DeployZoneHighlighter zones, ArenaConfig cfg,
            Tower[] structures, UIManager ui, ArenaInstaller installer)
        {
            FeelSettings feel = CreateOrLoad();
            DamageNumbers numbers = systems.AddComponent<DamageNumbers>();
            numbers.Setup(TmpSetup.GetOrCreateHeadFont(), TmpSetup.GetOrCreateHeadOutline(), feel);
            CameraShake shake = camera.gameObject.AddComponent<CameraShake>();
            shake.Setup(feel);
            installer.SetupFeel(numbers, shake);
            input.SetupPreview(BuildPreview(cfg, feel));
            zones.SetupFeel(feel);
            foreach (CardSlotView slot in ui.GetComponentsInChildren<CardSlotView>(true))
            {
                slot.SetupFeel(feel);
            }
            var shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            foreach (Tower tower in structures)
            {
                SpriteRenderer view = tower.GetComponentInChildren<SpriteRenderer>();
                tower.gameObject.AddComponent<SpriteFeedback>().Setup(view, feel);
                bool fortress = tower.name.Contains("Fortress");
                AddShadow(tower.transform, shadow, fortress ? FortressShadow : TowerShadow, SortingLayerNames.Buildings);
            }
        }

        /// <summary>Темний еліпс Shadows.png розміром size (тайлів) під об'єктом, на шарі layer під усім (order −1).</summary>
        public static SpriteRenderer AddShadow(Transform parent, Sprite shadow, Vector2 size, string layer)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            Vector2 s = shadow.bounds.size * 0.5f;                       // пляма займає ≈ половину кадру 192 px
            go.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shadow;
            sr.color = GamePalette.Dim(0.45f);
            sr.sortingLayerName = layer;
            sr.sortingOrder = -1;
            return sr;
        }

        private static DeployPreview BuildPreview(ArenaConfig cfg, FeelSettings feel)
        {
            var root = new GameObject("DeployPreview");
            var ghosts = new SpriteRenderer[Ghosts];
            var outlines = new SpriteRenderer[Ghosts * DeployPreview.OutlineCopies];
            Material silhouette = SilhouetteMaterial();
            for (int i = 0; i < Ghosts; i++)
            {
                ghosts[i] = Renderer(root.transform, "Ghost_" + i, null, SortingLayerNames.Units, PreviewOrder);
                for (int k = 0; k < DeployPreview.OutlineCopies; k++)
                {
                    SpriteRenderer o = Renderer(ghosts[i].transform, "Outline_" + k, null, SortingLayerNames.Units, PreviewOrder - 1);
                    o.sharedMaterial = silhouette;
                    outlines[i * DeployPreview.OutlineCopies + k] = o;
                }
            }
            SpriteRenderer fill = Renderer(root.transform, "Fill", ShapeSprites.Disc(), SortingLayerNames.Units, -3);   // під тілами юнітів — не тонує їх
            SpriteRenderer ring = Renderer(root.transform, "Ring", ShapeSprites.SpellRing(), SortingLayerNames.Vfx, 1);
            var markers = new SpriteRenderer[Markers];
            for (int i = 0; i < Markers; i++)
            {
                markers[i] = Renderer(root.transform, "Marker_" + i, ShapeSprites.Ring(), SortingLayerNames.Units, -1);   // під тілами, як кільце команди
            }
            SpriteRenderer cross = Renderer(root.transform, "Cross", AssetDatabase.LoadAssetAtPath<Sprite>(CrossPath), SortingLayerNames.Vfx, 2);
            float c = CrossSize / cross.sprite.bounds.size.x;
            cross.transform.localScale = new Vector3(c, c, 1f);
            cross.color = feel.invalidColor;
            DeployPreview preview = root.AddComponent<DeployPreview>();
            preview.Setup(cfg, ghosts, outlines, cross, feel);
            preview.SetupSpell(ring, fill, markers);
            return preview;
        }

        // Матеріал-силует для контуру привида (Art/Generated/GhostSilhouette.mat): асет, щоб шейдер потрапив у білд.
        private static Material SilhouetteMaterial()
        {
            string path = ShapeSprites.Root + "/GhostSilhouette.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            UnitAnimationGenerator.EnsureFolder(ShapeSprites.Root);
            mat = new Material(Shader.Find(SilhouetteShader));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, string layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
