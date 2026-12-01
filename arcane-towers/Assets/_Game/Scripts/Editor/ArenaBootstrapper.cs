// ============================================================
// Клас: ArenaBootstrapper
// Відповідальність: генерує сцену Assets/_Game/Scenes/Arena.unity кодом: камера (фон кольору води), тайли й тайлмап арени (TileAssetBuilder, ArenaTilemapBuilder),
//   Y-сортування на Renderer2D (RendererSettingsSetup), зони (ArenaVisualBuilder), дороги з waypoint-ами (LanePath),
//   6 споруд зі спрайтами Tiny Swords з TowerData (Tower + TowerView, дочірній View), EventSystem (InputSystemUIInputModule), Systems із BattleLoop, ArenaInstaller, GameManager, SpellCaster, UnitFactory,
//   PlayerInputController, AIController, DebugSpawnPanel, контейнер Units, смуги HP (ArenaVisualBuilder) і Canvas HUD (HudBuilder). Ставить сцену першою в Build Settings. Повторний запуск дає той самий вміст.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build Arena або AgentScripts/BuildArena.cs. Читає асети з Assets/_Game/Data
//   (ArenaConfig, Tower/Fortress, Warrior, MatchRules, PlayerDeck/EnemyDeck, AI/{Easy,Normal,Hard}), вбудований спрайт Square з пакета 2D Sprite, SortingLayerSetup. Лише Editor.
//   Ручні правки сцени заборонені — змінюй цей клас.
// Ключові правила GDD: §Р4 — арена 18×32, башти (±5,5; −9,5), фортеця (0; −13), камера ortho 16,5; §Р1 — EventSystem з InputSystemUIInputModule.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Audio;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using ArcaneTowers.Vfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class ArenaBootstrapper
    {
        private const string ScenePath = "Assets/_Game/Scenes/Arena.unity";
        private const string DataRoot = "Assets/_Game/Data/";
        // Вбудований квадрат пакета 2D Sprite — той самий, що дає меню GameObject → 2D Object → Sprites → Square.
        public const string SquarePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

        private const float CameraSize = 16.5f;                 // §Р4
        private const float TowerSize = 2f;                     // §Р4: слід башти 2×2 — ширина смуги HP
        private const float FortressSize = 3f;                  // фортеця 3×3
        private const string UiPack = "Assets/ThirdParty/Kenney_UIPack/PNG/";
        private static readonly float[] WaypointY = { -12f, -7f, 0f, 7f, 12f };   // свій бік, перед баштою, міст, ворожа башта, ворожий бік
        private static readonly Color BackgroundColor = new Color(0.278f, 0.671f, 0.663f);   // середній колір Water.png — за межами тайлів води

        private static Sprite _square;
        private static ArenaConfig _cfg;
        private static TowerData _towerData;
        private static TowerData _fortressData;
        private static UnitData _warrior;                       // для DebugSpawnPanel
        private static MatchRulesData _rules;
        private static DeckData _playerDeck;
        private static DeckData _enemyDeck;
        private static AIProfile[] _aiProfiles;                 // порядок кнопок меню: Easy, Normal, Hard
        private static Sprite _hpBar;                           // Kenney Grey button_rectangle_flat (9-slice): рамка й заповнення смуги HP, тонуються GamePalette (E8-T3)
        private static Sprite _arrow;                           // спрайт снаряда (Tiny Swords Arrow), E4-T7
        private static VfxLibrary _vfx;                         // бібліотека ефектів (VfxBuilder), E4-T7
        private static AudioMixer _mixer;                       // GameMixer (AudioMixerBuilder), E5-T1
        private static SoundLibrary _sounds;                    // SoundLibrary (SoundLibraryCreator), E5-T1
        private static MusicSet _music;                         // MusicSet (треки меню/бою/останньої хвилини), E5-T3
        private const string ArrowPath = "Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Troops/Archer/Arrow/Arrow.png";

        /// <summary>Створює або перезаписує Arena.unity з асетів Data і додає її першою в Build Settings.</summary>
        [MenuItem("Tools/Arcane Towers/Build Arena")]
        public static void BuildArena()
        {
            if (!LoadAssets())
            {
                Debug.LogError("ArenaBootstrapper: бракує асетів даних у Assets/_Game/Data — спершу Tools → Arcane Towers → Create Default Data.");
                return;
            }
            if (!TmpSetup.EnsureEssentials())
            {
                return;                                       // імпорт TMP триває; повторити Build Arena
            }
            int layersAdded = SortingLayerSetup.EnsureLayers();
            bool ySorting = RendererSettingsSetup.EnsureYSorting();
            int tiles = TileAssetBuilder.BuildAll();
            _vfx = VfxBuilder.BuildAll();                        // до NewScene: білдер робить тимчасові об'єкти в поточній сцені
            TmpSetup.SetDefaultFont(TmpSetup.GetOrCreateGameFont());   // E4-T8: Comfortaa з кирилицею — шрифт за замовчуванням TMP
            int icons = CardIconBuilder.BuildAll();
            int atlases = AtlasBuilder.BuildAll();                 // E4-T9: після іконок, бо UI-атлас включає Art/CardIcons
            int audioReimported = AudioImportRules.Apply();        // E5-T1: імпорт звуку, мікшер, бібліотека звуків
            _mixer = AudioMixerBuilder.BuildOrLoad();
            _sounds = SoundLibraryCreator.CreateOrUpdate();
            _music = SoundLibraryCreator.CreateOrUpdateMusicSet();   // E5-T3
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateCamera();
            ArenaTilemapBuilder.Build(_cfg);
            LanePath[] lanes = CreateLanes();
            Tower[] towers = CreateStructures();
            StructureHpBar[] hpBars = ArenaVisualBuilder.BuildHpBars(towers, _hpBar, TmpSetup.GetOrCreateHeadFont(), TmpSetup.GetOrCreateHeadOutline(),
                TowerSize, FortressSize);
            DeployZoneHighlighter zones = ArenaVisualBuilder.BuildDeployZones(_cfg, _square);
            CreateEventSystem();
            UIManager ui = HudBuilder.Build(hpBars, new[] { _aiProfiles[0].displayName, _aiProfiles[1].displayName, _aiProfiles[2].displayName }, _mixer,
                new[] { _aiProfiles[0].tagline, _aiProfiles[1].tagline, _aiProfiles[2].tagline });   // E8-T5: підписи рівнів
            CreateSystems(lanes, towers, camera, zones, ui);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            SetFirstInBuildSettings();
            Debug.Log("ArenaBootstrapper: saved=" + saved + " layersAdded=" + layersAdded + " ySortingChanged=" + ySorting + " tiles=" + tiles + " icons=" + icons + " atlases=" + atlases + " audioReimported=" + audioReimported + " path=" + ScenePath);
        }

        private static bool LoadAssets()
        {
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            _cfg = Load<ArenaConfig>("ArenaConfig.asset");
            _towerData = Load<TowerData>("Towers/Tower.asset");
            _fortressData = Load<TowerData>("Towers/Fortress.asset");
            _warrior = Load<UnitData>("Units/Warrior.asset");
            _rules = Load<MatchRulesData>("MatchRules.asset");
            _playerDeck = Load<DeckData>("Decks/PlayerDeck.asset");
            _enemyDeck = Load<DeckData>("Decks/EnemyDeck.asset");
            _aiProfiles = new[] { Load<AIProfile>("AI/Easy.asset"), Load<AIProfile>("AI/Normal.asset"), Load<AIProfile>("AI/Hard.asset") };
            _hpBar = AssetDatabase.LoadAssetAtPath<Sprite>(UiPack + "Grey/Default/button_rectangle_flat.png");
            _arrow = ArrowFrame();
            return _square != null && _arrow != null && _cfg != null && _towerData != null && _fortressData != null && _warrior != null && _rules != null
                && _playerDeck != null && _enemyDeck != null && _aiProfiles[0] != null && _aiProfiles[1] != null && _aiProfiles[2] != null
                && _towerData.spritePlayer != null && _fortressData.spriteDestroyed != null && _hpBar != null;
        }

        private static T Load<T>(string relativePath) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(DataRoot + relativePath);
        }

        // Arrow.png — аркуш 64×128 з двома кадрами стріли (Slice All, префікс Arrow); снаряд бере перший: Arrow_0_0 (дивиться праворуч).
        private static Sprite ArrowFrame()
        {
            foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(ArrowPath))
            {
                if (o is Sprite s && s.name == SliceConfig.SpriteName("Arrow", 0, 0)) return s;
            }
            return null;
        }

        private static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
            go.AddComponent<AudioListener>();                   // інакше Play сипле warning «no audio listeners»
            return cam;
        }

        // Порядок: [0] ліва, [1] права — індекс = LaneId.
        private static LanePath[] CreateLanes()
        {
            Transform lanes = new GameObject("Lanes").transform;
            return new[] { CreateLane("Lane_Left", LaneId.Left, _cfg.leftLaneX, lanes), CreateLane("Lane_Right", LaneId.Right, _cfg.rightLaneX, lanes) };
        }

        private static LanePath CreateLane(string name, LaneId id, float x, Transform parent)
        {
            var lane = new GameObject(name);
            lane.transform.SetParent(parent);
            var points = new Transform[WaypointY.Length];
            for (int i = 0; i < WaypointY.Length; i++)
            {
                var wp = new GameObject("WP_" + i);
                wp.transform.SetParent(lane.transform);
                wp.transform.position = new Vector3(x, WaypointY[i], 0f);
                points[i] = wp.transform;
            }
            LanePath path = lane.AddComponent<LanePath>();
            path.Setup(id, points);
            return path;
        }

        // Порядок у масиві фіксований: P_L, P_R, P_F, E_L, E_R, E_F — його читає CreateSystems.
        private static Tower[] CreateStructures()
        {
            Transform parent = new GameObject("Structures").transform;
            return new[]
            {
                Structure("P_Tower_L", parent, _cfg.playerLeftTower, _towerData, Team.Player),
                Structure("P_Tower_R", parent, _cfg.playerRightTower, _towerData, Team.Player),
                Structure("P_Fortress", parent, _cfg.playerFortress, _fortressData, Team.Player),
                Structure("E_Tower_L", parent, ArenaConfig.Mirror(_cfg.playerLeftTower), _towerData, Team.Enemy),
                Structure("E_Tower_R", parent, ArenaConfig.Mirror(_cfg.playerRightTower), _towerData, Team.Enemy),
                Structure("E_Fortress", parent, ArenaConfig.Mirror(_cfg.playerFortress), _fortressData, Team.Enemy)
            };
        }

        // Корінь (Tower + TowerView, масштаб 1) + дочірній «View» зі спрайтом команди з TowerData (pivot знизу — з імпорту E4-T2), шар Buildings.
        private static Tower Structure(string name, Transform parent, Vector2 pos, TowerData data, Team team)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var view = new GameObject("View");
            view.transform.SetParent(go.transform);
            view.transform.localPosition = Vector3.zero;
            view.transform.localScale = Vector3.one * data.visualScale;
            var sr = view.AddComponent<SpriteRenderer>();
            sr.sprite = team == Team.Player ? data.spritePlayer : data.spriteEnemy;
            sr.sortingLayerName = SortingLayerNames.Units;   // E4-T9: один шар з юнітами → сортування по Y, юніт за баштою ховається за нею
            go.AddComponent<TowerView>().Setup(sr, sr.sprite, data.spriteDestroyed);
            return go.AddComponent<Tower>();
        }

        // EventSystem з модулем нового Input System (§Р1) — щоб uGUI-кнопки працювали і PlayerInputController міг фільтрувати кліки по UI.
        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // Systems: BattleLoop (єдиний Update) + ArenaInstaller (Start → Init усього) + GameManager + SpellCaster + UnitFactory + PlayerInputController + VfxManager + DebugSpawnPanel.
        private static void CreateSystems(LanePath[] lanes, Tower[] t, Camera camera, DeployZoneHighlighter zones, UIManager ui)
        {
            var systems = new GameObject("Systems");
            BattleLoop loop = systems.AddComponent<BattleLoop>();
            ArenaInstaller installer = systems.AddComponent<ArenaInstaller>();
            installer.Setup(loop, _cfg, lanes, new[] { t[0], t[1] }, t[2], new[] { t[3], t[4] }, t[5]);
            installer.SetupData(_towerData, _fortressData, _rules, _playerDeck, _enemyDeck, _aiProfiles);
            installer.SetupUi(ui);
            systems.AddComponent<GameManager>();              // ArenaInstaller.Start бере через GetComponent
            systems.AddComponent<SpellCaster>();
            systems.AddComponent<AIController>();
            UnitFactory factory = systems.AddComponent<UnitFactory>();
            factory.Setup(_square, new GameObject("Units").transform);
            factory.SetupProjectileVisual(_arrow, _vfx.arrowTrail);
            systems.AddComponent<VfxManager>().Setup(_vfx);      // ArenaInstaller.Start → Init після GameEvents.ClearAll
            systems.AddComponent<AudioManager>().Setup(_sounds, MixerGroup("Combat"), MixerGroup("UI"));   // E5-T2
            systems.AddComponent<MusicPlayer>().Setup(_music, MixerGroup("Music"));                         // E5-T3
            PlayerInputController input = systems.AddComponent<PlayerInputController>();
            input.Setup(camera, zones);
            FeelBuilder.AddToScene(systems, camera, input, zones, _cfg, t, ui, installer);   // E8-T4: числа, трясіння, привид, тіні споруд
            systems.AddComponent<DebugSpawnPanel>().Setup(_cfg, _warrior);
        }

        // Група мікшера з точною назвою (FindMatchingGroups шукає за шляхом: «SFX» збіглося б і з SFX/UI).
        private static AudioMixerGroup MixerGroup(string name)
        {
            foreach (AudioMixerGroup g in _mixer.FindMatchingGroups(name))
            {
                if (g.name == name) return g;
            }
            throw new System.InvalidOperationException("ArenaBootstrapper: у мікшері немає групи " + name);
        }

        // Arena.unity — перша в Build Settings; решта сцен лишаються за нею.
        private static void SetFirstInBuildSettings()
        {
            EditorBuildSettingsScene[] old = EditorBuildSettings.scenes;
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            for (int i = 0; i < old.Length; i++)
            {
                if (old[i].path != ScenePath)
                {
                    list.Add(old[i]);
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
