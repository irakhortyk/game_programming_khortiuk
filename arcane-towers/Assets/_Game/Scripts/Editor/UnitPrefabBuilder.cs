// ============================================================
// Клас: UnitPrefabBuilder
// Відповідальність: генерує префаби вигляду Prefabs/Units/<Unit>_<Team>.prefab: корінь з UnitView; Body (SpriteRenderer шару Units/Air, Animator
//   з контролером; масштаб, tint і висота — з UnitData.visualScale/tintPlayer|tintEnemy/visualHeight, E4-T6); Shadow (Shadows.png Tiny Swords, еліпс,
//   темна, order −2); Ring (E8-T4: кільце кольору команди, з E8-T7 — ShapeSprites.Ring, order −1); SpriteFeedback (спалах/поява/згасання);
//   Hp (UnitHpBar: квадрати Square — тло + заповнення кольору команди, схована). Прописує префаби в UnitData.visualPrefabPlayer/visualPrefabEnemy. Ідемпотентно.
// Хто викликає / від чого залежить: UnitAnimationGenerator.GenerateAll (після контролерів) або меню Tools → Arcane Towers → Build Unit Prefabs.
//   Читає UnitVisualSpec.All, UnitData, контролери з Art/Animators, Square з пакета 2D Sprite. Лише Editor.
// Ключові правила GDD: §Р9 — шари Units/Air, pivot знизу (у спрайтах), тінь під юнітом; §Р5 — Air окремим шаром; тікет E4-T6 — параметри вигляду в даних.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEditor.Animations;
using ArcaneTowers.UI;
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class UnitPrefabBuilder
    {
        public const string PrefabsRoot = "Assets/_Game/Prefabs/Units";
        private const string UnitsRoot = "Assets/_Game/Data/Units";
        private const string ShadowSpritePath = "Assets/ThirdParty/TinySwords_CC0/Terrain/Ground/Shadows.png";
        private static readonly Vector3 ShadowScale = new Vector3(0.7f, 0.35f, 1f);   // пляма Shadows.png ≈ половина 192 px → еліпс ≈ 1,0 × 0,5 т
        private static readonly Color ShadowBase = GamePalette.Dim(0.4f);              // E8-T4: справжня тінь (чорнило); колір команди — на кільці
        private static readonly Vector2 RingSize = new Vector2(1.0f, 0.5f);           // E8-T4: кільце команди під юнітом (тайлів, × visualScale)
        private const float HpAbove = 1.35f;        // смуга HP над головою: × visualScale (+ visualHeight)
        private const float HpWidth = 1.2f, HpHeight = 0.26f, HpBorder = 0.07f;   // E8-T7: було 0,9 / 0,12 / 0,035 — смуга губилась у купі юнітів
        private static readonly Color HpBack = GamePalette.Dim(0.85f);          // E8-T3: кольори смуги — з арт-біблії
        private static readonly Color HpPlayer = GamePalette.PlayerLight;
        private static readonly Color HpEnemy = GamePalette.Enemy;

        [MenuItem("Tools/Arcane Towers/Build Unit Prefabs")]
        public static void BuildAllMenu()
        {
            BuildAll();
        }

        /// <summary>Префаб на кожен UnitVisualSpec + посилання в UnitData.</summary>
        public static void BuildAll()
        {
            UnitAnimationGenerator.EnsureFolder(PrefabsRoot);
            var shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(ArenaBootstrapper.SquarePath);
            foreach (UnitVisualSpec spec in UnitVisualSpec.All)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>(UnitsRoot + "/" + spec.unitAsset + ".asset");
                GameObject prefab = Build(spec, data, shadow, square);
                if (spec.team == Team.Player) data.visualPrefabPlayer = prefab;
                else data.visualPrefabEnemy = prefab;
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("UnitPrefabBuilder: " + UnitVisualSpec.All.Length + " префабів у " + PrefabsRoot);
        }

        /// <summary>Будує ієрархію в сцені, зберігає як префаб і прибирає тимчасовий об'єкт.</summary>
        public static GameObject Build(UnitVisualSpec spec, UnitData data, Sprite shadowSprite, Sprite square)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitAnimationGenerator.ControllersRoot + "/" + spec.Name + ".controller");
            if (ctrl == null) throw new System.InvalidOperationException("Немає контролера для " + spec.Name + " — спершу Generate Animations");
            bool air = data.kind == TargetKind.Air;
            bool player = spec.team == Team.Player;

            var root = new GameObject(spec.Name);
            var body = Child(root, "Body", new Vector3(0f, data.visualHeight, 0f), Vector3.one * data.visualScale);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = FirstIdleFrame(ctrl);
            sr.color = player ? data.tintPlayer : data.tintEnemy;
            sr.sortingLayerName = air ? SortingLayerNames.Air : SortingLayerNames.Units;
            var animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.applyRootMotion = false;   // speed не серіалізується — його ставить UnitView.Bind зі _animatorSpeed

            var shadowGo = Child(root, "Shadow", Vector3.zero, ShadowScale * data.visualScale);
            var ssr = shadowGo.AddComponent<SpriteRenderer>();
            ssr.sprite = shadowSprite;
            ssr.color = ShadowBase;
            ssr.sortingLayerName = SortingLayerNames.Units;
            ssr.sortingOrder = -2;   // під усіма тілами юнітів і під кільцем команди (−1, E8-T4)

            SpriteRenderer ring = BuildRing(root, RingSize * data.visualScale);
            UnitHpBar hpBar = BuildHpBar(root, square, HpAbove * data.visualScale + data.visualHeight, player ? HpPlayer : HpEnemy);
            root.AddComponent<UnitView>().Setup(body.transform, sr, animator, ring, hpBar, spec.lunge, spec.animSpeed);   // колір кільця — UnitView.Bind
            root.AddComponent<SpriteFeedback>().Setup(sr, FeelBuilder.CreateOrLoad());                                     // спалах, поява, згасання
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabsRoot + "/" + spec.Name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // Кільце команди (E8-T4): з E8-T7 — власне кільце ShapeSprites (товща смуга + край чорнилом), сплющене в еліпс size; над тінню, під тілами.
        private static SpriteRenderer BuildRing(GameObject root, Vector2 size)
        {
            Sprite sprite = ShapeSprites.Ring();
            Vector2 s = sprite.bounds.size;
            GameObject ring = Child(root, "Ring", Vector3.zero, new Vector3(size.x / s.x, size.y / s.y, 1f));
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = sprite;
            rsr.sortingLayerName = SortingLayerNames.Units;
            rsr.sortingOrder = -1;
            return rsr;
        }

        // Hp (неактивний до першої шкоди): Back і Fill — квадрати Square на WorldUI, розмір через localScale (як ArenaVisualBuilder.Quad).
        private static UnitHpBar BuildHpBar(GameObject root, Sprite square, float y, Color fillColor)
        {
            GameObject hp = Child(root, "Hp", new Vector3(0f, y, 0f), Vector3.one);
            Quad(hp, "Back", square, new Vector2(HpWidth + HpBorder * 2f, HpHeight + HpBorder * 2f), HpBack, 0);
            GameObject fill = Quad(hp, "Fill", square, new Vector2(HpWidth, HpHeight), fillColor, 1);
            UnitHpBar bar = hp.AddComponent<UnitHpBar>();
            bar.Setup(fill.transform, HpWidth);
            hp.SetActive(false);
            return bar;
        }

        private static GameObject Quad(GameObject parent, string name, Sprite sprite, Vector2 size, Color color, int order)
        {
            Vector2 unit = sprite.bounds.size;
            GameObject go = Child(parent, name, Vector3.zero, new Vector3(size.x / unit.x, size.y / unit.y, 1f));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = SortingLayerNames.WorldUI;
            sr.sortingOrder = order;
            return go;
        }

        private static GameObject Child(GameObject parent, string name, Vector3 localPos, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            return go;
        }

        // Перший кадр Idle для превʼю префаба (у грі кадри ставить Animator).
        private static Sprite FirstIdleFrame(AnimatorController ctrl)
        {
            var clip = ctrl.layers[0].stateMachine.defaultState.motion as AnimationClip;
            if (clip == null) return null;
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            return keys != null && keys.Length > 0 ? keys[0].value as Sprite : null;
        }
    }
}
