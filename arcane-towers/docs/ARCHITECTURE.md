# Arcane Towers — архітектура

> Оновлюється агентом після КОЖНОГО тікета (розділ «Оновити документацію»). Це шпаргалка студента до захисту: тут має бути все, що потрібно, щоб пояснити будь-який клас і зв'язок.

## Огляд
2D top-down тактична гра (Clash Royale-like), гравець проти ШІ. Unity 6 LTS, URP 2D, uGUI + TMP, новий Input System.
Ключовий принцип: **логіка окремо від представлення**. Логіка (юніти, башти, енергія, колода, правила, ШІ) працює через `Init(...)` / `Tick(dt)` і кидає події; UI, звук і VFX лише підписуються. Завдяки цьому ту саму логіку можна проганяти в EditMode-тестах і в headless-симуляції без графіки.

## Збірки й папки
| asmdef | Папка | Призначення | Посилання |
|---|---|---|---|
| `_Game` | `Assets/_Game/Scripts/` | runtime-код гри (rootNamespace `ArcaneTowers`); усі платформи | `Unity.InputSystem`, `Unity.TextMeshPro`, `UnityEngine.UI` |
| `_Game.Editor` | `Assets/_Game/Scripts/Editor/` | бутстрапери сцени/даних/асетів, меню Tools → Arcane Towers; лише Editor | `_Game`, `Unity.2D.Sprite.Editor`, `Unity.TextMeshPro` |
| `_Game.Tests` | `Assets/_Game/Tests/EditMode/` | EditMode-тести чистої логіки (NUnit) і стану асетів (`SliceConfigTests`); лише Editor, `UNITY_INCLUDE_TESTS` | `_Game`, `_Game.Editor` (з E4-T2), `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` (overrideReferences) |
| `_Game.PlayModeTests` | `Assets/_Game/Tests/PlayMode/` | PlayMode-тести (E6-T3): один `[UnityTest] FullMatchSmokeTests.FullMatchSmoke` — повний матч у Play зі сценою Arena (меню → Easy → ×10 → екран результату → «Ще раз»); без `includePlatforms` (інакше не потрапить у Play), `UNITY_INCLUDE_TESTS`; запуск через CLI лише асинхронно (`test run --mode playmode --async-tests true` → `test status`) | `_Game`, `UnityEngine.UI`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` (overrideReferences) |

Папки без коду: `Assets/_Game/Data/{Units,Cards,Spells,Towers,Decks,AI,Audio,Vfx}` (ScriptableObject-и), `Assets/_Game/{Prefabs/Units,Prefabs/Vfx,Art/CardIcons,Art/Atlases,Audio/GameMixer.mixer,Art/Animations,Art/Animators,Art/Fonts,Audio,Scenes}`, `Assets/ThirdParty/{TinySwords_CC0, FlappyBat_CC0, Kenney_UIPack, Kenney_ParticlePack, Kenney_Fonts}/` (сторонні паки, CC0; не редагувати, походження й ліцензії — `docs/ASSETS.md`, перелік PNG — `docs/asset-inventory.md`). Порожні папки тримає `.gitkeep` (Unity ігнорує файли з крапки). Шаблонна сцена: `Assets/_Game/Scenes/SampleScene.unity`.

## Головний цикл (BattleLoop)
`BattleLoop` (`Scripts/Core/BattleLoop.cs`) — єдиний MonoBehaviour з `Update` у грі. Усі ігрові компоненти реалізують `ITickable.Tick(dt)` і реєструються в циклі; порядок виклику = порядок реєстрації.
```
Unity-кадр
  └─ BattleLoop.Update()             // Time.deltaTime читається ЛИШЕ тут; крокує лише при GameManager.State == Playing (E2-T3)
       └─ BattleLoop.Step(dt)        // публічний: тести й симуляція викликають напряму, без Unity-кадрів
            ├─ Tower.Tick(dt) ×6     // E1-T5: кулдаун → (пере)вибір цілі → миттєвий удар
            ├─ Unit.Tick(dt) …       // E1-T7: state machine Moving/Attacking/Dead
            ├─ Projectile.Tick(dt) … // E1-T7: політ снаряда
            ├─ GameManager.Tick(dt)  // E2-T3: таймер 240 с → SideSnapshot ×2 → MatchRules.Evaluate → Ended + MatchEnded
            ├─ AIController.Tick(dt) // E3-T1: раз на thinkInterval → AIContext.Build → IAIBrain.Decide → CardPlayService.TryPlay
            └─ після циклу: прибрати всіх із буфера _toRemove
```
- `Register` без дублікатів. `Unregister` під час `Step` — відкладено (буфер, щоб не ламати ітерацію); поза `Step` — одразу.
- Вхід у сцену: `ArenaInstaller.Start` (на `Systems`) → `UnitRegistry.Clear()` → `Tower.Init(data, team, lane, loop)` для 6 споруд → башта сама реєструється в `UnitRegistry` і `BattleLoop` → `GameManager.Init(rules, ctx, loop)` + `loop.SetGameManager` + `StartMatch()` (E2-T3; кнопка «Грати» — E3-T4).
- `Tower.Tick(dt)`: мертва — нічого; `_cooldown -= dt`; ціль нема/мертва/поза `IsInAttackRange` → `TargetSelector.FindBest(Position, team, targets, attackRange + Radius, UnitRegistry.All)`; ціль є і `_cooldown ≤ 0` → `target.TakeDamage(damage)`, `GameEvents.RaiseAttack`, `_cooldown = attackInterval`. Перший постріл — одразу (кулдаун стартує з 0). Снаряд поки миттєвий.

Кадр `BattleLoop` (E7-T1):
```mermaid
flowchart TD
    A["Unity-кадр"] --> B["BattleLoop.Update()"]
    B --> C{"GameManager.State == Playing?"}
    C -- "ні (Ready / Ended)" --> Z["логіка стоїть, малюється лише вигляд"]
    C -- так --> D["Step(Time.deltaTime)"]
    D --> E["_stepping = true"]
    E --> F{"є наступний ITickable у списку?"}
    F -- так --> G{"він уже в буфері _toRemove?"}
    G -- "так (знятий у цьому кроці)" --> F
    G -- ні --> H["t.Tick(dt) у порядку реєстрації:<br/>SpellCaster, Tower ×6, GameManager, AIController (у симуляторі — 2), далі Unit / Projectile у порядку появи"]
    H --> F
    F -- ні --> I["_stepping = false"]
    I --> J["прибрати зі списку всіх із _toRemove, очистити буфер"]
    J --> K["LateUpdate представлення: UIManager, CardSlotView, EndScreenView, UnitView, TowerView, ProjectileView, AudioManager, MusicPlayer"]
```
Тести й `BattleSimulator` викликають `Step(dt)` напряму — без `Update` і без перевірки стану (стан перевіряє сам `GameManager.Tick`).

## Ядро: діаграма класів (E7-T1)
Лише ядро бою (15 класів із тікета + інтерфейси, через які вони зв'язані). Повний перелік — таблиця «Класи» нижче.
Стрілки: `..|>` реалізує інтерфейс, `*--` володіє (створює в `Init`), `-->` викликає, `..>` використовує дані.
```mermaid
classDiagram
    direction TB
    class ITickable {
        <<interface>>
        +Tick(dt)
    }
    class ITargetable {
        <<interface>>
        +InstanceId
        +Team
        +Kind
        +Position
        +Radius
        +IsAlive
        +TakeDamage(amount)
        +Heal(amount)
    }
    class IAIBrain {
        <<interface>>
        +Decide(context) AIAction
    }
    class BattleLoop {
        -List~ITickable~ _tickables
        -List~ITickable~ _toRemove
        +Register(tickable)
        +Unregister(tickable)
        +Step(dt)
    }
    class GameManager {
        +State
        +Outcome
        +Elapsed
        +TimeLeft
        +Player
        +Enemy
        +Init(rules, ctx, loop, playerDeck, enemyDeck, seed)
        +StartMatch()
        +Tick(dt)
        +Snapshot(team) SideSnapshot
    }
    class PlayerSide {
        +Team
        +Energy
        +Deck
    }
    class EnergyBank {
        +Current
        +Max
        +Tick(dt, elapsed)
        +CanAfford(cost) bool
        +TrySpend(cost) bool
    }
    class Deck {
        +Hand
        +NextInQueue
        +Play(handIndex) CardData
    }
    class CardPlayService {
        +TryPlay(side, handIndex, point) PlayResult
    }
    class Unit {
        +State
        +Data
        +Health
        +Init(data, team, lane, loop, ctx)
        +Tick(dt)
    }
    class UnitCombat {
        +CurrentTarget
        +Evaluate(pos, radius, dt) CombatDecision
        +TryAttack(dt) bool
    }
    class UnitMovement {
        +GetLaneDestination(pos, objective)
        +GetChaseDestination(pos, targetPos)
        +Step(pos, target, speed, dt)$
        +ViaBridge(pos, target, kind, bridge, riverMinY, riverMaxY)$
    }
    class Tower {
        +IsFortress
        +Lane
        +Health
        +Init(data, team, lane, loop)
        +Tick(dt)
    }
    class Health {
        +Current
        +Max
        +IsAlive
        +TakeDamage(amount)
        +Heal(amount)
        +Died
    }
    class TargetSelector {
        <<static>>
        +FindBest(from, team, mask, sightRange, candidates)$
        +IsInAttackRange(from, selfRadius, target, attackRange)$
    }
    class UnitRegistry {
        <<static>>
        +All$
        +Register(target)$
        +Unregister(target)$
        +Clear()$
    }
    class AIController {
        +Init(side, service, brain, profile, game, arena, loop)
        +Tick(dt)
    }
    class ScoreBrain {
        +Decide(context) AIAction
    }

    BattleLoop --> ITickable : Step кличе Tick
    ITickable <|.. GameManager
    ITickable <|.. Unit
    ITickable <|.. Tower
    ITickable <|.. AIController
    ITargetable <|.. Unit
    ITargetable <|.. Tower
    IAIBrain <|.. ScoreBrain
    GameManager *-- "2" PlayerSide : Player і Enemy
    PlayerSide *-- EnergyBank
    PlayerSide *-- Deck
    CardPlayService --> GameManager : State == Playing?
    CardPlayService --> PlayerSide : TrySpend, Play
    AIController --> IAIBrain : Decide
    AIController --> CardPlayService : TryPlay
    Unit *-- Health
    Unit *-- UnitCombat
    Unit *-- UnitMovement
    Tower *-- Health
    UnitCombat ..> TargetSelector : FindBest
    Tower ..> TargetSelector : FindBest
    UnitCombat ..> UnitRegistry : All
    Tower ..> UnitRegistry : All
    UnitRegistry o-- ITargetable
```
Гравець і ШІ грають карти через той самий `CardPlayService.TryPlay`; `TargetSelector` сам реєстр не читає — кандидатів (`UnitRegistry.All`) йому передає викликач.

## Класи
Повноту таблиці перевіряє `python docs/tools/check_architecture.py` (кожен `.cs` у `Assets/_Game/Scripts` і кожен оголошений у ньому тип; очікувано «пропусків: 0»).

| Клас | Файл | Відповідальність | Залежності / хто викликає |
|---|---|---|---|
| `GameVersion` | `Scripts/Core/GameVersion.cs` | константа версії гри `Version = "0.0.1"` | `SanityTests`; пізніше HUD/меню |
| `Team`, `TeamUtil` | `Scripts/Core/Team.cs` | enum сторони бою; `Opposite(team)`, `ForwardY(team)` (+1 гравець, −1 ворог) | усі ігрові компоненти |
| `TargetKind`, `TargetMask`, `TargetMaskUtil` | `Scripts/Core/TargetKind.cs` | тип цілі, маска дозволених цілей (flags), `Allows(mask, kind)` | `TargetSelector`, `UnitData`, `TowerData`, `TargetMaskTests` |
| `ITargetable` | `Scripts/Core/ITargetable.cs` | інтерфейс цілі: InstanceId, Team, Kind, Position, Radius, IsAlive, `TakeDamage`, `Heal` | реалізують Unit і Tower; читають `UnitRegistry`, `TargetSelector`; `SpellCaster` б'є/лікує |
| `UnitData` | `Scripts/Units/UnitData.cs` | SO з параметрами типу війська (§Р6) | Unit/UnitCombat/UnitMovement, CardData |
| `TowerData` | `Scripts/Buildings/TowerData.cs` | SO з параметрами башти/фортеці (§Р6), `isFortress` | Tower, ArenaBootstrapper |
| `ArenaConfig` | `Scripts/Core/ArenaConfig.cs` | SO з геометрією арени (§Р4) + `Mirror(point/zone)` для ворога; `showDebug` — dev-панель і лог ШІ (з E6-T4 вимкнено в асеті та в `DefaultDataCreator`) | ArenaBootstrapper, UnitMovement, CardPlayService, ШІ |
| `DefaultDataCreator` | `Scripts/Editor/DefaultDataCreator.cs` | Editor: створює/оновлює стартові асети даних — 4 `UnitData` + 4 `CardData` (через хелпери `Unit(...)`/`Card(...)`), Tower/Fortress, ArenaConfig, MatchRules (єдине місце з цифрами балансу в коді); E8-T6: `visualScale` юнітів ×1,2 (Воїн 1,2, Лучник 1,1, Голем 2,0, Дрон 0,95 / висота 0,7); E8-T5: `AIProfile.tagline`; E8-T9: Голем — світлий «пісковик» замість темного сіро-синього tint, Дрон — tint білий (окремі сині/червоні кадри); E8-T9: Голем — tint білий (кам'яний аркуш) | меню Tools → Arcane Towers → Create Default Data |
| `ArenaVisualBuilder` | `Scripts/Editor/ArenaVisualBuilder.cs` | Editor: зони `DeployZones/{Zone_L, Zone_R}` + `DeployZoneHighlighter`, смуги HP, спільний `Quad(...)` (сіра земля/річка/дороги замінені тайлмапом у E4-T4); E8-T7: смуга HP споруди — від видимої верхівки (`OpaqueTop`: вершини tight-сітки спрайта) + 0,12 т; контур зон 0,16 т, непрозорий; E8-T9: плашка HP 0,6 т, шрифт 5,6; E8-T9: край зони — пунктир (`Dashes`, штрих 0,55 / проміжок 0,3 т) | `ArenaBootstrapper` |
| `ArenaCells` | `Scripts/Editor/ArenaCells.cs` | struct: `ArenaConfig` → клітинки тайлмапу (клітинка (cx, cy) = світ [cx; cx+1) × [cy; cy+1)): `MinX..MaxX` = −9..8, `MinY..MaxY` = −16..15, рядки річки −1..0; `ColumnOf(x)` = floor (5,5 → 5; −5,5 → −6); `Inside`, `IsRiver`, `IsGrass` | `ArenaTilemapBuilder`, `ArenaDecorBuilder`; `TerrainEdgesTests` |
| `TerrainEdges` | `Scripts/Editor/TerrainEdges.cs` | чиста `Pick(up, down, left, right)` → (рядок, колонка) у блоці 4×5 Tilemap_Flat: пляма 3×3 з краями/кутами, вертикальна смужка (колонка 3), горизонтальна (рядок 3), одиночний (3,3); пісок — та сама сітка, колонка +5 | `ArenaTilemapBuilder`; `TerrainEdgesTests` |
| `TileAssetBuilder` | `Scripts/Editor/TileAssetBuilder.cs` | Editor: `Art/Tiles/<name>.asset` (прості `Tile`, без коллайдера): `Flat_r_c` ×34, `Bridge_r_c` ×10, `Water`, `Deco_01..18` — разом 63; `Get(name)`; ідемпотентно | `ArenaBootstrapper` (перед тайлмапом), меню Build Tiles |
| `ArenaTilemapBuilder` | `Scripts/Editor/ArenaTilemapBuilder.cs` | Editor: `Arena` (Grid) з Tilemap-ами `Water` (Ground −10, з E8-T2 — на весь світ `WorldCoast` ±42 × ±19), `Ground` (трава арени й бічних материків з краями за `TerrainEdges`, Ground 0), `Roads` (пісок 1 тайл по x = ±5,5 зі заокругленими кінцями + мости 3×2 з трьох прольотів `Bridge_{1,2,3}_0`, Ground 1), `Decor` (шар Decor −1). Лише візуал — логіка читає `ArenaConfig`; E8-T9: трава материків — окремий тайлмап `MainlandGround` з тоном `WorldDecorBuilder.MainlandTint` (арена — «герой» кадру) | `ArenaBootstrapper` |
| `ArenaDecorBuilder` | `Scripts/Editor/ArenaDecorBuilder.cs` | Editor: декор `Deco_01..17` на половині гравця з `System.Random(Seed = 20261108)`, дзеркально на половину ворога; не на дорогах (±1), не біля споруд (Чебишев ≤ 2,5), не біля річки (1 рядок); у зонах розміщення — лише пучки трави `Flat_0_4`; E8-T9: декор 15 % клітинок (було 7 %), без стовпів і вказівників (Deco 16–17 читались як юніти / «не можна») | `ArenaTilemapBuilder` |
| `WorldCoast` | `Scripts/Editor/WorldCoast.cs` | Editor (E8-T2): геометрія світу в клітинках — вода ±42 × ±19 (вистачає на 21:9 при size 16,5), два бічні материки з берегом на 12..15 клітинок від центру (випадкове блукання зі seed 20261128, сходинки ≤ 1); `IsLand` = трава арени або материк, `IsShore` — суша біля води (8 сусідів) | `ArenaTilemapBuilder`, `WorldDecorBuilder` |
| `WorldDecorBuilder` | `Scripts/Editor/WorldDecorBuilder.cs` | Editor (E8-T2): корінь `Arena/World`: анімована піна `Foam` на кожній береговій клітинці (шар Ground, order −5 — над водою, під травою); на кожному материку — 3 сині будинки (село гравця, y −11…−5) і 3 червоні (село ворога, y 5…11), копальня праворуч / опудало ліворуч, 4 вівці, до 38 дерев, до 24 кущів/каменів (шар Decor, сортування по Y); до 8 каменів у воді (5×5 води навколо). `System.Random(20261128)`, відстань між об'єктами за радіусами. У логіку нічого не реєструється; E8-T9: `MainlandTint` (0,62; 0,65; 0,72) на декорі материків | `ArenaTilemapBuilder.Build`; `SpriteLoop` |
| `ArenaPropsBuilder` | `Scripts/Editor/ArenaPropsBuilder.cs` | Editor (рецензія v1.2, раунд 2): корінь `ArenaProps` — 3 анімовані дерева й вівця Tiny Swords на кожній половині арени в середній смузі `|x| < 3` (юніти там не ходять, карти не ставляться); позиції віддзеркалено відносно (0; 0); лише вигляд | `ArenaTilemapBuilder.Build`; помічники `WorldDecorBuilder` (`Sprite`, `Loop`, `Frames`) |
| `CardsPanelBuilder` | `Scripts/Editor/CardsPanelBuilder.cs` | Editor: будує сторінку «Карти» в Canvas HUD — затемнення, пергамент, сітка 4 в ряд (комірка 380 × 310) з усіх `CardData` у `Data/Cards` (війська за ціною, потім заклинання), кнопка «Назад». Нова карта потрапляє на сторінку після Build Arena | `HudBuilder.Build` (після `StartPanelBuilder`; кнопка «Карти» — у `StartPanelBuilder`) |
| `RendererSettingsSetup` | `Scripts/Editor/RendererSettingsSetup.cs` | Editor: на `Assets/Settings/Renderer2D.asset` через SerializedObject — Transparency Sort Mode = Custom Axis, вісь (0; 1; 0): більший y → далі → малюється першим (юніт нижче перекриває вищого). Ідемпотентно | `ArenaBootstrapper` |
| `ParticleKit` | `Scripts/Editor/ParticleKit.cs` | хелпери ParticleSystem кодом: `System(go, duration, lifetime, size, color, frames, order)` — без циклу, burst-емісія, TextureSheetAnimation у режимі Sprites, матеріал URP `Sprite-Unlit-Default`, шар Vfx; `Burst`, `Circle`, `Velocity`, `FadeOut`, `Grow`, `RandomSize`, `Gravity`, `RandomRotation`, `Kenney(name)` | `VfxPresets` |
| `VfxPresets` | `Scripts/Editor/VfxPresets.cs` | описи 9 ефектів: MeleeHit/ProjectileHit (circle_05, 8/6 іскор, 0,3/0,25 с), ArrowTrail (цикл, 10 на тайл), Fireball_Projectile (кадри Fire, вниз 10 т/с), Fireball_Explosion (кадри Explosions, діаметр 5 + дим smoke_04), Heal (symbol_01 зелені, коло 3, вгору 1,5), TowerDestroyed (Explosions 4 + дим 2 с + уламки dirt_02 з гравітацією), Deploy (пил), UnitDeath (хмарка); E8-T4: кольори з `GamePalette` (іскри золоті/піна, дим теплий `WoodDark`, пил `Path`, лікування `Heal`); вибух фаєрбола 6 тайлів + 24 іскри жару; E8-T9: дим — піксельні клуби `ShapeSprites.Puff` кольору попелу (чорнило + пергамент, альфа 0,55), коротший | `VfxBuilder` |
| `VfxBuilder` | `Scripts/Editor/VfxBuilder.cs` | Editor: `Prefabs/Vfx/Vfx_*.prefab` з `VfxPresets` і `Data/Vfx/VfxLibrary.asset`; кадри з `SliceConfig` (Explosion, Fire); викликається з Build Arena до `NewScene` | меню Tools → Arcane Towers → Build VFX |
| `HudBuilder` | `Scripts/Editor/HudBuilder.cs` | Editor (E8-T3, переписано під 16:9): Canvas `HUD` (Overlay, CanvasScaler 1920×1080, match 0,5); вузол `BattleHud` (`BattleHudView`) з двома пергаментними панелями, що не перекривають арену (на 1920×1080 вона займає x ≈ 665…1255 px): **ліва** вгорі 400×400 — таймер на жовтій стрічці (Russo One 52), «Знищено башт», стрічки «Ви N» / «ШІ N» (`ScoreView`), «Рівень: …»; **права** внизу 420×770 — «Далі» + наступна карта, рука 2×2 (слоти 0 1 — верхній ряд, 2 3 — нижній, картки 176×232), смуга енергії 10 поділок з числом у «краплі»; поза `BattleHud` — `EndScreen`, `StartPanel`. Кольори — `GamePalette`; E8-T5: банери `FightBanner` (червона стрічка) і `FinalMinuteBanner` (синя) у `BattleHud`, `ScreenFader` — останній елемент Canvas; параметр `taglines`; E8-T7: таймер з обведенням + `TimerView.SetupRibbon`; «Далі» й міні-картка — група по центру; банер «Бій!» 420 px, «Остання хвилина» — жовта стрічка 1000×130, 50 pt; підписи лівої панелі 28 pt; E8-T8: `BattleHudView.SetupWorldBars(HpBars)`; E8-T9: таймер і рахунок через `RibbonText`; банер «Остання хвилина» 840×116, вище | `ArenaBootstrapper.BuildArena`; перевірка — `AgentScripts/HudOverlapCheck` |
| `FeelBuilder` | `Scripts/Editor/FeelBuilder.cs` | Editor (E8-T4): `CreateOrLoad()` — `FeelSettings.asset`; `AddToScene(...)` — `DamageNumbers` на Systems, `CameraShake` на камеру, `DeployPreview` (4 привиди, коло, хрестик), пульс зон, `SetupFeel` карток, `SpriteFeedback` і тінь `Shadows.png` під кожною спорудою, посилання в `ArenaInstaller.SetupFeel`; `AddShadow(...)`; E8-T7: привиди з 4 копіями-контурами (`Art/Generated/GhostSilhouette.mat`), `Fill`/`Ring`/12 `Marker_i` з `ShapeSprites`, хрестик 1,6 т | `ArenaBootstrapper.CreateSystems` (один виклик); `UnitPrefabBuilder` |
| `ShapeSprites` | `Scripts/Editor/ShapeSprites.cs` | Editor (E8-T7): генерує власні форми в `Art/Generated` (PNG, Sprite Single, ідемпотентно): `Ring` (кільце: біла смуга + край чорнилом — кільце команди, маркер цілі), `SpellRing` (тонка межа радіуса), `Disc` (заливка), `CardFrame` (рамка вибору картки 9-slice із заокругленими кутами); білий тонується кольором рендерера; E8-T9: `PixelDrop` (піксельна крапля ціни/енергії/ручки), `Puff` (піксельний клуб диму 16 px); E8-T9: `PixelHeart` (серце 11×10 за `HeartRows`, сіре — тонується) для іконки й частинок лікування | `FeelBuilder`, `UnitPrefabBuilder`, `CardSlotBuilder` |
| `PixelDroneBuilder` | `Scripts/Editor/PixelDroneBuilder.cs` | Editor (E8-T9): піксельний Дрон із кажана bevouliin (CC0): кадр → сітка 46 px (покриття ≥ 0,5), кольори → рампа команди з `GamePalette`, контур чорнилом 1 px; синя й червона версії `Art/Units/Drone/Drone_{Blue,Red}_{1,2}.png`, Point, PPU під розмір кажана; ThirdParty не змінюється | `UnitAnimationGenerator.GenerateAll`, `UnitVisualSpec` |
| `StoneGolemBuilder` | `Scripts/Editor/StoneGolemBuilder.cs` | Editor (E8-T9, варіант А): кам'яний Голем із аркушів Warrior (CC0): броня → холодний сланець (рецензія v1.2: рампа `Ink` + `Foam`, мох 7 %; `RebuildAll` перемальовує аркуші поверх наявних; до v1.2 — теплий камінь з `Wood` палітри) з детермінованими крапинками й мохом, контур і командні кольори лишаються, фігура ×1,15 ширше; `Art/Units/Golem/Golem_{Blue,Red}.png`, Point/PPU 64, нарізка як у Warrior; ThirdParty не змінюється | `UnitAnimationGenerator.GenerateAll`, `SliceConfigCreator`, `UnitVisualSpec` |
| `SpearmanSheetBuilder` | `Scripts/Editor/SpearmanSheetBuilder.cs` | Editor (після E7-T5, «Списник без списа»): аркуші `Art/Units/Spearman/Spearman_{Blue,Red}.png` з гобліна з факелом Tiny Swords (CC0): вогонь та іскри прибрано (рівно три кольори вогню + колір іскор), осиротілий контур полум'я знято, напрям держака — від руки до обмотки факела, держак подовжено на 9 px і домальовано сталевий наконечник-листок 16 × 10 px з контуром чорнилом; нарізка як у Torch (7 × 5: Idle, Run, AttackSide/Down/Up) | `UnitAnimationGenerator.GenerateAll`, `SliceConfigCreator`, `UnitVisualSpec` |
| `MomentsBuilder` | `Scripts/Editor/MomentsBuilder.cs` | Editor (E8-T5): `Banner(...)` — стрічка Tiny Swords з текстом Russo One з обведенням → `BannerView`; `Fader(canvas)` → `ScreenFader`; `Confetti(parent)` — шматочки 18×28 кольорів палітри → `ConfettiView`; E8-T9: текст банера через `RibbonText` | `HudBuilder`, `EndScreenBuilder` |
| `StartPanelBuilder` | `Scripts/Editor/StartPanelBuilder.cs` | Editor: затемнення + пергаментна панель `Carved_9Slides` з назвою гри та підзаголовком, ряд кнопок рівнів (`Button_Blue_9Slides`, назви з `AIProfile.displayName`, рамка вибраного — Kenney `button_square_border` з `fillCenter = false`), повзунки «Музика»/«Звуки» (`UiFactory.Slider` → `VolumeSettingsView`, E5-T3), червона «Грати» → `StartPanelView`; E8-T5: логотип — назва на жовтій стрічці між синім і червоним замками, підписи рівнів з `AIProfile.tagline`, підписи гучності над повзунками, `SetupFeel`; E8-T8: панель 700 px з рівними відступами, підзаголовок Russo One, рамка рівня `ShapeSprites.CardFrame`, «Грати» 414×126 / 58 pt, доріжка повзунків `WoodDark`, затемнення 0,75; E8-T9: повзунки — заливка `Gold`, ручка `TextLight` (фіолетовий — лише енергія), логотип через `RibbonText`; E8-T9: підписи рівнів — Russo One (у меню один шрифт) | `HudBuilder` |
| `UiFactory` | `Scripts/Editor/UiFactory.cs` | Editor-хелпери uGUI: `Rect` (точковий якір), `Stretch`, `Image`, `Text` (TMP), `Button` (кольоровий), `Sliced` (9-slice Image), `SpriteButton` (SpriteSwap), `Slider` (рамка + заповнення + кругла ручка, 0…1); E8-T3: `Centered` (pivot по центру), `Head` (текст HeadFont, опційно з обведенням), `Inset` (відступ від бортика); `Sliced` для Point-спрайтів ставить `pixelsPerUnitMultiplier = UiSkin.PixelArtPpu`; E8-T9: `RibbonText(ribbon, sprite, side, ...)` — текст по центру видимої смуги стрічки (рядки з альфою > 0,5 у середньому стовпці спрайта, без «хвостів»), `CenterGeoAligned` | `HudBuilder`, `CardSlotBuilder`, `EndScreenBuilder`, `StartPanelBuilder` |
| `UiSkin` | `Scripts/Editor/UiSkin.cs` | набір спрайтів і кольорів HUD (`Load()`): панель `Carved_9Slides`, кнопки `Button_Blue/Red_9Slides(_Pressed)`, стрічка `Ribbon_Yellow_3Slides` (Tiny Swords); рамка `button_square_border`, рамка смуги `button_rectangle_flat`, «крапля» ціни `icon_circle` (Kenney); шрифт `GameFont`; кольори EnergyPurple, TextDark, Dim; E8-T3: + `HeadFont` (Russo One) і `HeadOutline` (обведення чорнилом), стрічки `Ribbon_Blue/Red_3Slides`, «крапля» й смуги — сірі Kenney, тонуються кольорами `GamePalette`; власні кольори прибрано; `PixelArtPpu = 100/64` — множник PPU для 9-slice Tiny Swords (1 піксель арту = 1 UI-одиниця, тонкі чіткі бортики); E8-T9: `CostCircle` = `ShapeSprites.PixelDrop` | усі UI-білдери |
| `CardSlotBuilder` | `Scripts/Editor/CardSlotBuilder.cs` | Editor: картка руки/«наступна»: кнопка Tiny Swords, іконка карти по центру, назва під верхнім бортиком (авторозмір 12–22, без перенесення), ціна у фіолетовій «краплі», затемнення (той самий спрайт чорним), рамка вибору (лише бортик) → `CardSlotView.Setup(..., icon)`; E8-T3: переписано — картка 176×232 з центром у панелі, назва Russo One всередині бортика (авто-розмір 14–24, до 2 рядків), іконка, ціна в «краплі» кольору енергії з обведеним числом, затемнення «скільки бракує» (Filled Vertical від верху), золота рамка вибору; E8-T7: рамка вибору — `ShapeSprites.CardFrame` (заокруглені кути) золотом, створюється ДО ціни (крапля не обрізається); затемнення в межах бортика (14 px); «Далі» без назви, більша іконка й крапля; E8-T9: іконка по центру вільного місця під назвою на темнішому колі-медальйоні (`ShapeSprites.Disc`), назва над затемненням, цифра ціни `CenterGeoAligned` | `HudBuilder` |
| `EndScreenBuilder` | `Scripts/Editor/EndScreenBuilder.cs` | Editor: затемнення + панель `Carved_9Slides` 1000×560: заголовок (ПЕРЕМОГА/ПОРАЗКА/НІЧИЯ), рядок башт/HP, кнопки «Ще раз» і «Меню» → `EndScreenView.Setup(..., panel)`; E8-T5: кнопки в окремому вузлі `Buttons`, заголовок з обведенням, конфеті (`MomentsBuilder.Confetti`), `SetupMoments`; E8-T8: панель 960×560, зірки Kenney (тон `Gold`) над заголовком, рядок причини, стрічки-заголовки «Ви»/«ШІ», рядки «Знищено башт» і «HP споруд», «Ще раз» — червона головна, «Меню» — синя вторинна; E8-T9: таблиця по центру панелі (−50 px), конфеті під панеллю | `HudBuilder` |
| `CardIconBuilder` | `Scripts/Editor/CardIconBuilder.cs` | Editor: `Art/CardIcons/<cardId>.png` 128×128 → `CardData.icon`: військо — спрайт Body префаба гравця (перший кадр Idle) з його tint-ом, куля — кадр `Fire_0_3`, лікування — серце Kenney зеленим; пікселі копіюються з PNG на диску (обрізка до непрозорих меж, «найближчий сусід», 90 % іконки) без камери; імпорт Sprite/Point/PPU 100; E8-T6: лікування — колір `GamePalette.Heal`, `HardenAndOutline` (альфа ≥ 0,1 → 1, контур чорнилом 4 px), параметр `WriteIcon(..., hardOutline)`; E8-T7: `WriteGrey` — `<cardId>_off.png` (яскравість × 0,8) → `CardData.iconDisabled`; E8-T9: межі іконки — за пікселями з альфою > 0,5 (серце — свій поріг), тому всі іконки однаково по центру; серце — 3 плоскі тони (`Tone`); E8-T9: серце — `ShapeSprites.PixelHeart`; `HardenAndOutline` прибрано | `ArenaBootstrapper.BuildArena`; меню Build Card Icons; `UiSkinTests` |
| `AtlasBuilder` | `Scripts/Editor/AtlasBuilder.cs` | Editor: Sprite Atlas V2 `Art/Atlases/{Units,Buildings,World,UI,UIKenney,Vfx,VfxKenney}.spriteatlasv2` з папок-джерел (`SpriteAtlasAsset.Add/Save` + `SpriteAtlasImporter`: без обертання/щільного пакування і компресії, max 4096; Point для піксель-арту Tiny Swords, Bilinear для Kenney); E8-T2: світові атласи Units/Buildings/World/Vfx — з mipmap і padding 8, UI — без mipmap, padding 4 (`HasMipmaps(name)`); атлас `Tiles` замінено на `World` (піна, камені у воді, Deco, дерева, вівці; будинки й копальня — у Buildings), тайли землі/води/мостів в атласи не входять (тайлмап бере їх з аркушів з mipmap — без швів); `DeleteStale()` видаляє атласи, яких нема в списку; вмикає `EditorSettings.spritePackerMode = SpriteAtlasV2`; E8-T9: атлас Units бере `Art/Units/Drone` замість `FlappyBat_CC0` | `ArenaBootstrapper.BuildArena` (після іконок); меню Build Atlases; `AtlasTests` |
| `SoundId` | `Scripts/Audio/SoundId.cs` | enum 16 звукових подій: CardPlayed, Deploy, MeleeHit, ArrowShot, ArrowHit, FireballCast, FireballExplode, Heal, TowerShot, TowerDestroyed, UnitDeath, UiClick, Victory, Defeat, Draw, Denied | `SoundLibrary`, AudioManager (E5-T2) |
| `SoundEntry` | `Scripts/Audio/SoundEntry.cs` | запис бібліотеки: id, `variants[]`, volume, pitchJitter, maxSimultaneous, minInterval (дані для обмеження накладання в E5-T2) | `SoundLibrary` |
| `SoundLibrary` | `Scripts/Audio/SoundLibrary.cs` | SO `Data/Audio/SoundLibrary.asset`: `entries`, `musicBattle`, `musicLastMinute`; `Get(id)`, `HasClips(id)` | `SoundLibraryCreator` заповнює; AudioManager/MusicPlayer читають; `SoundLibraryTests` |
| `SoundLibraryCreator` | `Scripts/Editor/SoundLibraryCreator.cs` | Editor: заповнює бібліотеку кліпами Kenney за шаблоном імені `^prefix\d*$` (`Clips(folder, prefix)`: cloth → cloth1..4, не clothBelt) і музикою з `ThirdParty/Music/`; SFX: jitter 0,06, max 4, інтервал 0,04; джингли: 1 кліп, без накладання | меню Create Sound Library; `ArenaBootstrapper.BuildArena` |
| `AudioImportRules` | `Scripts/Editor/AudioImportRules.cs` | Editor: `AudioImporter` для всіх кліпів ThirdParty — SFX: Decompress On Load, Force To Mono, Vorbis 0,7; `Music/`: Streaming, стерео, Vorbis 0,5, Load In Background; реімпорт лише при зміні | меню Apply Audio Import Rules; `ArenaBootstrapper.BuildArena` |
| `AudioMixerBuilder` | `Scripts/Editor/AudioMixerBuilder.cs` | Editor: `Audio/GameMixer.mixer` з групами Master → Music, SFX → (Combat, UI) і expose `MusicVol`, `SfxVol` через reflection на внутрішні `UnityEditor.Audio.AudioMixerController` (`CreateMixerControllerAtPath`, `CreateNewGroup`, `AddChildToParent`, `exposedParameters`) — публічного API немає; готовий мікшер не чіпає | меню Build Audio Mixer; `ArenaBootstrapper.BuildArena`; `SoundLibraryTests` |
| `VoiceLimiter` | `Scripts/Audio/VoiceLimiter.cs` | чисте рішення «грати / ні»: `CanPlay(id, max, minInterval, now)` — вільний голос із 16, копій id < max, від попереднього запуску id ≥ minInterval; `OnStarted/OnFinished`; час ззовні, без Unity | `AudioManager`; `VoiceLimiterTests` |
| `SoundRouting` | `Scripts/Audio/SoundRouting.cs` | чисті правила: `ForAttack(attacker)` (ближній юніт → MeleeHit, дальній → ArrowShot, башта → TowerShot), `ForSpell(effect, resolved)`, `ForOutcome`, `IsUi` (UiClick, Denied, CardPlayed, джингли → група UI), `IsCritical` (джингли, TowerDestroyed, FireballExplode), `Pan(x)` = x/9 × 0,5 | `AudioManager`; `VoiceLimiterTests` |
| `AudioManager` | `Scripts/Audio/AudioManager.cs` | представлення звуку на `Systems`: `Setup(library, combat, ui)` (бутстрапер), `Init(input, ui, seed)` (ArenaInstaller) — пул 16 `AudioSource`, підписки на `GameEvents` (CardPlayed, UnitSpawned → Deploy, AttackPerformed, ProjectileHit → ArrowHit, SpellCast/Resolved, TowerDestroyed, UnitDied, MatchEnded), `PlayerInputController.PlayRejected` → Denied, `UIManager.ButtonClicked` → UiClick; `Play(id, pos)` — випадковий варіант і pitch ±jitter (`System.Random(seed)`), панорама за x, група Combat/UI; критичний звук при повному пулі перериває найстаріший некритичний; `LateUpdate` звільняє голоси, що дограли; `ActiveVoices`, `PeakVoices` (debug-панель) | `ArenaBootstrapper`, `ArenaInstaller.Start`; без нього гра працює |
| `Crossfade` | `Scripts/Audio/Crossfade.cs` | чиста `Volumes(t, out old, out new)`: cos(t·π/2) / sin(t·π/2), обрізано до [0; 1] — рівноваговий перехід (сума квадратів 1) | `MusicPlayer`; `CrossfadeMathTests` |
| `VolumeMath` | `Scripts/Audio/VolumeMath.cs` | `LinearToDecibels(v)` = 20·log10 v (0 → −80 дБ), `DecibelsToLinear` | `VolumeSettingsView`; `CrossfadeMathTests` |
| `MusicSet` | `Scripts/Audio/MusicSet.cs` | SO `Data/Audio/MusicSet.asset`: menuTrack, battleTrack, finalTrack, fade 2 с, endFade 1 с, menuVolume 0,5 | `SoundLibraryCreator.CreateOrUpdateMusicSet`; `MusicPlayer` |
| `MusicPlayer` | `Scripts/Audio/MusicPlayer.cs` | музика на `Systems`: два `AudioSource` A/B у групі Music; `PlayTrack(clip, fade, volume)` — крос-фейд у `LateUpdate` по unscaled time (той самий кліп → лише гучність; null → у тишу); `Init(game)`: меню (Ready) → menuTrack × 0,5; `MatchStarted` → battleTrack 1,0; `FinalMinuteStarted` → finalTrack за 2 с; `MatchEnded` → фейд-аут 1 с. Без корутин | `ArenaBootstrapper` → Setup; `ArenaInstaller.Start` → Init |
| `TmpSetup` | `Scripts/Editor/TmpSetup.cs` | Editor: `EnsureEssentials()` — тихий імпорт TMP Essential Resources з пакета ugui; `GetOrCreateGameFont()` — статичний TMP-шрифт `Art/Fonts/GameFont SDF.asset` з Comfortaa (OFL, SDF 72 pt, атлас 2048) з повним набором символів `CharacterSet()` (ASCII, кирилиця U+0400–045F, Ґґ, типографіка), fallback `LiberationSans SDF`; `SetDefaultFont()` — шрифт за замовчуванням у TMP Settings; `ImportPackage` під `#pragma warning disable 0618` (E6-T4: API застаріле, але TMP Essentials — саме .unitypackage); E8-T3: спільний `GetOrCreate(source, path, name)`; `GetOrCreateHeadFont()` — `Art/Fonts/HeadFont SDF.asset` з Russo One (той самий набір символів; бракує лише ЀЍѐѝ — не українські), `GetOrCreateHeadOutline()` — пресет `HeadFont SDF Outline.mat` (OUTLINE_ON, ширина 0,22, колір `GamePalette.Ink`) | `ArenaBootstrapper`, `UiSkin`, `ArenaVisualBuilder` (HP-числа) |
| `BuildScript` | `Scripts/Editor/BuildScript.cs` | Editor (E6-T4): `BuildWindows()` — StandaloneWindows64 лише зі сценою Arena у `Build/Windows/ArcaneTowers.exe` (або шлях з аргументу `-buildOutput`) через `BuildPipeline.BuildPlayer`, підсумок (результат, МБ, с, помилки/попередження) у консоль, у batch mode при невдачі `EditorApplication.Exit(1)`; `ApplyPlayerSettings()` — назва, 1920×1080 Windowed (`defaultIsNativeResolution = false`), Run In Background, іконка `Art/Icon/AppIcon.png` (замок Tiny Swords через `CardIconBuilder.WriteIcon`, 128×128) як Default Icon (`SetIcons(NamedBuildTarget.Unknown)`); splash типовий | меню Tools → Arcane Towers → Build Windows / Apply Player Settings; CLI `unity build … --execute-method ArcaneTowers.Editor.BuildScript.BuildWindows` |
| `AssetInventory` | `Scripts/Editor/AssetInventory.cs` | Editor: обходить PNG в `Assets/ThirdParty/`, читає ширину/висоту з PNG-заголовка (IHDR, big-endian; не залежить від імпорту й Max Size), вгадує сітку кадрів (`GuessGrid`: «N у ряд» або «C×R @192/128») і пише `docs/asset-inventory.md` | меню Tools → Arcane Towers → Asset Inventory; `BuildReport` чистий (можна тестувати) |
| `SliceConfig` (+ `SliceEntry`, `SliceRow` у `SliceEntry.cs`) | `Scripts/Editor/SliceConfig.cs` | Editor-SO `Data/Art/SliceConfig.asset`: список аркушів {path, cellW, cellH, pivot, prefix, rows[{rowIndex, animName}]}; правило імен `SpriteName(prefix, row, col)` = `{prefix}_{row}_{col}` (рядок 0 — верхній); `Find/Contains(path)` | `SliceConfigCreator`, `SpriteSheetSlicer`, `SpriteImportRules`, E4-T3 (анімації за rows), `SliceConfigTests` |
| `SliceConfigCreator` | `Scripts/Editor/SliceConfigCreator.cs` | Editor: створює/перезаписує `SliceConfig.asset` за інвентарем E4-T1: Warrior/Archer Blue+Red (192, pivot (0,5; 0,30), рядки Idle/Run/Attack…/Shoot…), Dead (128), Explosions/Fire/Foam (центр), Tilemap_Flat/Bridge_All (64, без рядків); E8-T2: Tree (192, pivot (0,5; 0,2), рядки Idle/Hit/Stump), HappySheep_Idle (128, pivot (0,5; 0,3)), Rocks_01..04 (128, центр) — 17 аркушів. Ідемпотентно; E8-T9: аркуші `Golem_{Blue,Red}` (ті самі рядки, що Warrior), `UnitPivot` public | меню Tools → Arcane Towers → Create Slice Config |
| `SpriteImportRules` | `Scripts/Editor/SpriteImportRules.cs` | Editor: для всіх Texture2D у `Assets/ThirdParty/` через `TextureImporterSettings`: Sprite, Uncompressed, alphaIsTransparency, FullRect, Clamp, maxSize 2048; mipmap (E8-T2) — лише Tiny Swords поза `UI/` (на 1080p тайл 64 px малюється ≈ 33 px: Point без mipmap «рябить», з mipmap GPU бере рівень 32 px); таблиця `Rules` по паку: TinySwords Point/64 PPU, FlappyBat Bilinear/400, Kenney UI і Particle Bilinear/100; Multiple для шляхів зі `SliceConfig`, інакше Single; `/Buildings/` → pivot (0,5; 0,1). Реімпорт лише якщо знімок налаштувань змінився (ідемпотентно) | меню Tools → Arcane Towers → Apply Import Rules |
| `SpriteSheetSlicer` | `Scripts/Editor/SpriteSheetSlicer.cs` | Editor: `SliceGrid(path, cellW, cellH, pivot, prefix)` через `ISpriteEditorDataProvider` (пакет `com.unity.2d.sprite`): читає PNG з диска (`LoadImage`, не чіпає isReadable), пропускає клітинки без непрозорих пікселів, зберігає `spriteID` за іменем, пише `ISpriteNameFileIdDataProvider`, `Apply` + `SaveAndReimport`; `SliceAll()` проходить `SliceConfig` і логує кількість на аркуш | меню Tools → Arcane Towers → Slice All |
| `UnitVisualSpec` | `Scripts/Editor/UnitVisualSpec.cs` | таблиця `All` «юніт × команда → аркуш/анімації, швидкість аніматора, ривок»: Warrior/Archer = Tiny Swords Blue/Red; Golem = кліпи Warrior_Blue/Red, аніматор 0,5; Drone = 2 кадри кажана, ривок 0,15. Масштаб/tint/висота — не тут, а в `UnitData` (E4-T6); E8-T9: кадри Дрона — `PixelDroneBuilder.FramePath(player, n)` | `UnitAnimationGenerator`, `UnitPrefabBuilder`, `UnitVisualTests` |
| `UnitAnimationGenerator` | `Scripts/Editor/UnitAnimationGenerator.cs` | Editor: `Art/Animations/<Unit>_<Team>/{Idle,Run,Attack,Dead}.anim` з кадрів рядка (`RowSprites(config, prefix, animName)` за `SliceConfig.rows`), `ObjectReferenceKeyframe` + `EditorCurveBinding.PPtrCurve("", SpriteRenderer, m_Sprite)`, 10 fps, `loopTime` для Idle/Run, `stopTime` = кадрів/10; `Art/Animators/<Unit>_<Team>.controller` (`Controller`: IsMoving/Attack/Dead, Idle↔Run без exit time, AnyState→Attack→Idle після exit time, AnyState→Dead); потім `UnitPrefabBuilder.BuildAll`; E8-T9: `GenerateAll` спершу викликає `PixelDroneBuilder.EnsureAll` | меню Tools → Arcane Towers → Generate Animations |
| `UnitPrefabBuilder` | `Scripts/Editor/UnitPrefabBuilder.cs` | Editor: `Prefabs/Units/<Unit>_<Team>.prefab`: корінь `UnitView`; `Body` (SpriteRenderer шару Units/Air, Animator; масштаб = `UnitData.visualScale`, tint = `tintPlayer`/`tintEnemy`, підйом = `visualHeight`); `Shadow` (Shadows.png Tiny Swords, еліпс 0,7×0,35 × масштаб, order −1); `Hp` (`UnitHpBar`: квадрати Square 0,9×0,1 на WorldUI, тло + заповнення кольору команди, над головою 1,35 × масштаб + висота, схована); прописує в `UnitData.visualPrefabPlayer/Enemy`; E8-T4: тінь — темна (`GamePalette.Dim`, order −2), окремо кільце команди `Ring` (order −1), на корені `SpriteFeedback` з `FeelSettings`; E8-T7: кільце команди — `ShapeSprites.Ring` (товща смуга + край чорнилом), смуга HP 1,0 × 0,16 з рамкою 0,05 | `UnitAnimationGenerator.GenerateAll`; меню Build Unit Prefabs |
| `Health` | `Scripts/Core/Health.cs` | MonoBehaviour без Update: `Init(maxHp)`, `Current`/`Max`/`IsAlive`/`Fraction`, `TakeDamage` (ігнор ≤0 і по мертвому, clamp ≥0), `Heal` (лише живому, ≤Max); НЕ викликає Destroy | власники Unit/Tower (E1-T3/E1-T4); `HealthTests`; UI/звук/VFX — лише через події |
| `UnitRegistry` | `Scripts/Core/UnitRegistry.cs` | static-реєстр цілей: `Register` (без дублікатів), `Unregister`, `All`, `Clear`, `Enemies(team)`, `NextInstanceId()` (1, 2, 3… — `GetInstanceID` у Unity 6.6 застарів); `List<ITargetable>`, без LINQ, без фільтрації за життям | Unit/Tower реєструються в Init, знімаються за `Health.Died`; бій передає `All` у `TargetSelector`; `UnitRegistryTests` |
| `TargetSelector` | `Scripts/Core/TargetSelector.cs` | чиста функція §Р5 `FindBest(from, selfTeam, mask, sightRange, candidates)` і `IsInAttackRange(from, selfRadius, target, attackRange)`; не звертається до `UnitRegistry`, без Physics2D | UnitCombat, Tower; `TargetSelectorTests` |
| `FakeTarget` | `Tests/EditMode/Fakes/FakeTarget.cs` | тестова реалізація `ITargetable` з відкритими властивостями; `TakeDamage` лише накопичує `DamageTaken` | `TargetSelectorTests`, `UnitRegistryTests` (лише `_Game.Tests`) |
| `LaneId` | `Scripts/Core/Lane.cs` | enum дороги: `Left`, `Right` | `LanePath`; пізніше CardPlayService, UnitMovement |
| `LanePath` | `Scripts/Core/LanePath.cs` | маршрут дороги (MonoBehaviour на `Lane_Left`/`Lane_Right`): `Setup(laneId, waypoints)`, `Count`, `GetWaypoint(i)`, `NextIndex(team, i)` (гравець +1, ворог −1, clamp на краях), `ClosestIndex(pos)` | `ArenaBootstrapper` заповнює; UnitMovement читає; `LanePathTests` |
| `ArenaBootstrapper` | `Scripts/Editor/ArenaBootstrapper.cs` | Editor: генерує `Scenes/Arena.unity` з `ArenaConfig.asset` (камера, `Arena`, `Lanes`, `Structures`, `Systems`), ставить сцену першою в Build Settings; усі цифри вигляду (ширина дороги 2, міст 3, башта 2×2, фортеця 3×3, waypoint y = −12/−7/0/7/12) — тут | меню Build Arena; `AgentScripts/BuildArena.cs` |
| `SortingLayerSetup` | `Scripts/Editor/SortingLayerSetup.cs` | Editor: додає в `TagManager.asset` Sorting Layers `Ground, Decor, Buildings, Units, Air, Vfx, WorldUI` (ідемпотентно, стабільні id); константи назв шарів | `ArenaBootstrapper`; пізніше префаби юнітів/VFX/WorldUI |
| `ITickable` | `Scripts/Core/ITickable.cs` | інтерфейс кроку логіки `Tick(dt)` | реалізує Tower, далі Unit/Projectile; викликає `BattleLoop` |
| `BattleLoop` | `Scripts/Core/BattleLoop.cs` | єдиний `Update` у грі; `Register`/`Unregister`/`Count`/`Step(dt)`; буфер видалення під час кроку; `SetGameManager` — `Update` крокує лише при `Playing` | `ArenaBootstrapper` ставить на `Systems`; Tower/Unit реєструються в Init; `BattleLoopTests` |
| `GameEvents` | `Scripts/Core/GameEvents.cs` | static-події: `AttackPerformed`, `ProjectileHit` (E4-T7), `TowerDestroyed`, `UnitSpawned`, `UnitDied`, `MatchStarted`, `FinalMinuteStarted` (E5-T3, один раз при Elapsed ≥ 180), `MatchEnded`, `SpellCast`, `SpellResolved`, `CardPlayed`; `Raise*`; `ClearAll` перед новим матчем і в тестах | логіка кидає; UI, VfxManager, AudioManager, MusicPlayer слухають |
| `Tower` | `Scripts/Buildings/Tower.cs` | башта/фортеця: `ITargetable` + `ITickable`; `Init(data, team, lane?, loop)`, `Tick` (кулдаун, FindBest, миттєвий удар), `IsFortress`, `Lane` (`LaneId?`, null у фортеці), `Health`; після смерті — зняття з реєстру й циклу, `TowerDestroyed`; вигляд не чіпає (E4-T5). Без Destroy | `ArenaInstaller` → Init; `BattleLoop` → Tick; `TowerTests` |
| `TowerView` | `Scripts/Buildings/TowerView.cs` | вигляд споруди: `Setup(sprite, intact, destroyed)` (Editor), `Bind(tower)` після `Tower.Init` — ціла картинка, підписка `Health.Died` → спрайт руїн + трясіння 0,3 с (синус 40 рад/с, амплітуда 0,12 т, згасає) у `LateUpdate`; `IsDestroyedShown`; E8-T4: у `Bind` прив'язує `SpriteFeedback` споруди (лише спалах удару; замість згасання — руїни); E8-T9: руїни ×1,4 (`RuinsScale`, лише вигляд) | `ArenaBootstrapper.Structure` → Setup; `ArenaInstaller.InitSide` → Bind; `StructureVisualTests` |
| `ArenaInstaller` | `Scripts/Core/ArenaInstaller.cs` | точка входу сцени: `Start` (виняток) → `UnitRegistry.Clear`, `GameEvents.ClearAll`, збирає `ArenaContext`, `UnitFactory.Init`, `SpellCaster.Init`, `Init` 6 споруд + `TowerView.Bind`, `GameManager.Init(rules, ctx, loop, decks, seed = TickCount)`, гейт `BattleLoop`, `new CardPlayService`, `PlayerInputController.Init`, `UIManager.Init`, `VfxManager.Init`, `AudioManager.Init(input, ui, seed + 3)`; далі `StartMatchWith(MatchSettings.SelectedProfile)` (Restart) або `ShowStartPanel`. `StartMatchWith(profile)`: `MatchSettings.Select`, мозок `ScoreBrain`/`RandomBrain` (seed профілю або годинник), `AIController.Init`, `StartMatch`; `Setup/SetupData/SetupUi` — бутстрапер; props `Loop`, `Context`, `Game`, `CardPlay`; E8-T4: `SetupFeel(DamageNumbers, CameraShake)`; їхній `Init` — після `GameEvents.ClearAll`, поруч із `VfxManager.Init` | бутстрапер; `BattleLoop`; усі системи на `Systems`; AgentScripts |
| `ArenaContext` | `Scripts/Core/ArenaContext.cs` | звичайний клас-«карта»: `Config`, `GetLane(laneId)`, `GetBridge(laneId)`, `GetFortress(team)`, `GetTower(team, lane)`, `GetLaneObjective(attacker, lane)` — жива ворожа башта дороги, інакше ворожа фортеця; `Factory` (UnitFactory, null у тестах) | будує `ArenaInstaller.Start`; читають Unit/UnitMovement, пізніше CardPlayService, ШІ; `ArenaContextTests` |
| `UnitState` | `Scripts/Units/UnitState.cs` | enum `Moving`, `Attacking`, `Dead` для switch у `Unit.Tick` | `Unit` |
| `Unit` | `Scripts/Units/Unit.cs` | юніт: `ITargetable` + `ITickable`; `Init(data, team, lane, loop, ctx)` — Health, `UnitMovement`, `UnitCombat`, реєстрація, `UnitSpawned`; `Tick` — state machine (див. діаграму нижче); на `Died` → `Dead`, зняття з реєстру/циклу, `UnitDied`, `Destroy(0,5 с)` лише в Play (сіріє лише квадрат без префаба) | `UnitFactory.Spawn` (або тест) → Init; `BattleLoop` → Tick; `UnitTests`, `UnitCombatTests` |
| `UnitMovement` | `Scripts/Units/UnitMovement.cs` | звичайний клас руху: `static Step(pos, target, speed, dt)` (`Vector2.MoveTowards`, без перестрибу), `static ViaBridge(...)` (правило річки), `GetLaneDestination(pos, objective)` (waypoint-и → ціль), стан `NextWaypoint` | `Unit`; `UnitMovementTests` |
| `UnitCombat`, `CombatDecision` | `Scripts/Units/UnitCombat.cs`, `CombatDecision.cs` | бойова «голова» (звичайний клас): `Evaluate(pos, radius, dt)` → `{Target, InRange}` — відпускає мертву/далеку (`sightRange × 1,2`) ціль, шукає нову раз на 0,25 с (після втрати — одразу); `TryAttack(dt)` — кулдаун (перший удар одразу) | `Unit.Tick`; `UnitCombatTests` |
| `Projectile` | `Scripts/Units/Projectile.cs` | снаряд (`ITickable`): `Init(target, damage, speed, loop)`, `static Create(...)` без спрайта; летить до поточної позиції цілі, влучає при ≤ 0,2 від краю її тіла → шкода + `GameEvents.ProjectileHit(point, target)` (E4-T7); мертва ціль → зникає; Destroy лише в Play | `Unit` (дальній бій) через `UnitFactory.SpawnProjectile` або `Create`; `ProjectileTests`, `VfxTests` |
| `ProjectileView` | `Scripts/Units/ProjectileView.cs` | дочірній «View» снаряда: `LateUpdate` повертає спрайт стріли за зсувом позиції батька (atan2; кадр `Arrow_0_0` дивиться праворуч). Лише візуал | `UnitFactory.AddArrowView` |
| `UnitFactory` | `Scripts/Units/UnitFactory.cs` | MonoBehaviour на `Systems`: `SetHeadless(true)` (E6-T1: префаби вигляду ігноруються — лише квадрати, без Animator/UnitView); `Spawn(data, team, lane, pos)` — корінь з `Unit.Init` + дочірній екземпляр `UnitData.visualPrefabPlayer/Enemy` і `UnitView.Bind` (E4-T3); без префаба — квадрат `bodyRadius × 2` кольору команди (шар `Units`; `Air` → шар `Air` + тінь); `SpawnCard(card, team, lane, pos)` — `spawnCount` юнітів із детермінованим розкидом `SpreadOffset(i, count, spread)` по колу; `SpawnProjectile(...)` — кадр стріли Tiny Swords `Arrow_0_0` ×0,5 + `ProjectileView` + слід `VfxLibrary.arrowTrail` (E4-T7; без `SetupProjectileVisual` — квадратик 0,2 на `Vfx`). Усе спавниться під контейнер `Units`; `Setup(sprite, unitsParent)`/`SetupProjectileVisual(arrow, trail)` — бутстрапер, `Init(loop, ctx)` — `ArenaInstaller.Start` (у тестах `TestArena`) | `CardPlayService.TryPlay` → `SpawnCard`; `DebugSpawnPanel`/AgentScripts → `Spawn`; `Unit` через `ArenaContext.Factory` |
| `UnitView` | `Scripts/Units/UnitView.cs` | вигляд юніта (корінь префаба `Prefabs/Units/<Unit>_<Team>`): `Bind(unit)` після `Unit.Init` — тінь кольору команди, `UnitHpBar.Bind(Health)`, `Animator.speed`, ефект появи; `LateUpdate` (дозволений виняток) — `IsMoving` = `State == Moving`, `flipX` за знаком Δx руху/цілі, зміщення Body = поява («падіння» з 0,3 т за 0,2 с, E4-T6) + ривок (атака без кадрів, 0,15 т за 0,15 с, Дрон); `GameEvents.AttackPerformed` (attacker == unit) → тригер `Attack`; `UnitDied` → тригер `Dead`. Нічого не рахує для гри; E8-T4: поле `_shadow` тепер кільце команди (Kenney icon_outline_circle) у кольорах `GamePalette.PlayerLight` / `Enemy`; у `Bind` прив'язує `SpriteFeedback` (поява, спалах, згасання); E8-T9: `Spread(InstanceId)` — сталий візуальний зсув дітей (тіло, тінь, кільце, HP) до ±0,14 × ±0,1 т, щоб юніти в одній точці не зливались; логічна позиція не змінюється | `UnitFactory.Spawn` → Bind; `UnitPrefabBuilder` → `Setup` |
| `UnitHpBar` | `Scripts/Units/UnitHpBar.cs` | маленька смуга HP над юнітом (вузол `Hp` префаба): `Bind(Health)` ховає її; `Damaged/Healed` → показати й оновити (масштаб Fill по x = Fraction, ліве ребро на місці); `Died` → сховати | `UnitPrefabBuilder` → `Setup`; `UnitView.Bind` → `Bind` |
| `VfxLibrary` | `Scripts/Vfx/VfxLibrary.cs` | SO `Data/Vfx/VfxLibrary.asset`: префаби `meleeHit`, `projectileHit`, `arrowTrail`, `fireballProjectile`, `fireballExplosion`, `heal`, `towerDestroyed`, `deploy`, `unitDeath`; `maxActive` 40; `fireballDropHeight` 6 | `VfxBuilder` заповнює; `VfxManager`, `UnitFactory` (слід) читають; `VfxTests` |
| `VfxManager` | `Scripts/Vfx/VfxManager.cs` | представлення ефектів на `Systems`: `Setup(library)` (бутстрапер), `Init()` (ArenaInstaller після `ClearAll`) підписує `AttackPerformed` (ближній юніт → `meleeHit` на цілі; башта → `projectileHit`), `ProjectileHit`, `SpellCast` (Damage → куля зверху: `startLifetime` = `delay`, швидкість = висота/`delay`), `SpellResolved` (Damage → вибух, Heal → серця), `TowerDestroyed`, `UnitSpawned` → `deploy`, `UnitDied` → `unitDeath`; `Instantiate` + `Destroy(go, тривалість + 0,2)`; понад `maxActive` — пропускає. Без нього гра працює (headless) | `VfxTests` |
| `FeelSettings` | `Scripts/Vfx/FeelSettings.cs` | SO (E8-T4) `Data/Vfx/FeelSettings.asset`: усі тривалості, амплітуди й кольори відгуків вигляду — спалах удару, поява/згасання юніта, числа урону (підйом, життя, розмір, кольори, пул), трясіння камери (фаєрбол / башта / фортеця), привид і пульс зон, тремтіння картки; E8-T5: банери (in/hold/out), екран результату (затемнення, перехлест, набігання, затримка кнопок), конфеті (кількість, життя, швидкість, гравітація), затемнення переходів (`fadeTime`), «дихання» меню; E8-T7: `ghostOutlineColor/Width`, `spellRingAlpha`, `spellFillAlpha`, `markerAlphaMin`, `markerPulseSpeed`, `timerPulseAmplitude/Speed`; привид 0,8, зони 0,16–0,32, числа урону 9; E8-T8: `endStarDelay`, `endStarIn`, `menuUnselectedTint`; затемнення результату 0,75 / 0,85 (UI змішується в лінійному кольорі — 0,55 виглядало світлим), конфеті 72; E8-T9: `menuUnselectedTint` 0,82; E8-T9: числа урону жовто-білі | `FeelBuilder` створює; `SpriteFeedback`, `DamageNumbers`, `CameraShake`, `DeployPreview`, `DeployZoneHighlighter`, `CardSlotView` |
| `SpriteFeedback` | `Scripts/Vfx/SpriteFeedback.cs` | view (E8-T4): відгук спрайта на `Health` — червоний спалах на кожну шкоду (`flashColor` множиться на спрайт), поява юніта масштабом 0 → 1 з перехлестом (easeOutBack), згасання після смерті; `Bind(health, popIn, fadeOnDeath)` | `UnitView.Bind` (true, true), `TowerView.Bind` (false, false) |
| `DamageNumbers` | `Scripts/Vfx/DamageNumbers.cs` | view (E8-T4) на `Systems`: спливаючі «-N» над спорудами на кожну шкоду; над юнітами — лише від заклинань: `Health.Damaged/Healed` юнітів → черга, `SpellResolved` у тому ж виклику показує записи в радіусі заклинання (+1), решта черги відкидається в `LateUpdate`; «+N» зеленим для лікування; TextMeshPro Russo One з обведенням з `ObjectPool` (`CreatedCount` не росте); E8-T8: рамка тексту 5 × 1,4 (число «-3000» шрифтом 9 не влазило) | `FeelBuilder` → Setup; `ArenaInstaller.Start` → Init(ctx) |
| `CameraShake` | `Scripts/Vfx/CameraShake.cs` | view (E8-T4) на камері: трясіння шумом Перліна з лінійним згасанням — фаєрбол (`SpellResolved`, Damage) слабко, башта сильно, фортеця (`TowerDestroyed`, `IsFortress`) найсильніше; сильніше перекриває слабше; після трясіння камера точно в базовій позиції (0; 0) | `FeelBuilder` → Setup; `ArenaInstaller.Start` → Init() |
| `SortingLayerNames` | `Scripts/Core/SortingLayerNames.cs` | константи назв Sorting Layers (runtime) | `UnitFactory`, `ArenaBootstrapper`, `SortingLayerSetup` |
| `DebugSpawnPanel` | `Scripts/UI/DebugSpawnPanel.cs` | dev-панель IMGUI (`OnGUI` — дозволений виняток): «P/E Warrior L/R», «Kill E Tower L», «x1/x4 speed», рядок `units: N  t=…  voices: a/16 (peak p)` (E5-T2); малюється лише при `ArenaConfig.showDebug` і лише в Editor / Development Build — `OnGUI` під `#if UNITY_EDITOR || UNITY_ENABLE_CHECKS` (E6-T4; компонент у релізному exe лишається, щоб сцена не мала missing script); `Spawn(team, lane)` на краю свого боку, `KillTower(team, lane)` | Unity `OnGUI`; AgentScripts; на `Systems`, `UnitFactory`/`ArenaInstaller`/`AudioManager` через `GetComponent` |
| `PlayerInputController` | `Scripts/UI/PlayerInputController.cs` | MonoBehaviour з `Update` (дозволений виняток — ввід): `SelectCard(i)`/`ClearSelection`, ЛКМ (`Mouse.current`) → `Camera.ScreenToWorldPoint` → `TryPlayAt(point)` → `CardPlayService.TryPlay`; клік по UI відсікає `EventSystem.IsPointerOverGameObject`; ПКМ/Escape знімають вибір; зони показує лише для Troop; події `SelectionChanged(int)`, `PlayRejected(PlayResult)`; E8-T4: `SetupPreview(DeployPreview)` — щокадру, поки вибрано карту й курсор не над UI, `DeployPreview.Track(card, точка)`, інакше `Hide()` | Unity `Update`; HUD (E2-T7) → `SelectCard`; `Setup(camera, zones)` — бутстрапер, `Init(service, side)` — `ArenaInstaller`; `PlayerInputControllerTests` |
| `DeployZoneHighlighter` | `Scripts/UI/DeployZoneHighlighter.cs` | показує/ховає квадрати зон `DeployZones/{Zone_L, Zone_R}` (`Setup(zones)`, `SetVisible`, `Visible`); E8-T4: `SetupFeel(feel)` — заливка (світла, `GamePalette.Foam`) пульсує між `zoneAlphaMin/Max`; контур — 4 тонкі краї кольору гравця (`ArenaVisualBuilder`) | `PlayerInputController`; створює `ArenaVisualBuilder` |
| `DeployPreview` | `Scripts/UI/DeployPreview.cs` | view (E8-T4): підказка під курсором — привиди юнітів (перший кадр Idle з префаба гравця, × spawnCount, зсуви `UnitFactory.SpreadOffset`, альфа `ghostAlpha`), для заклинання — коло радіуса `SpellData.radius` (зелене / червоне), поза зоною — усе `invalidColor` + хрестик; валідність — ті самі `DeployRules`, що й у `CardPlayService`; E8-T7: привид альфа 0,8 + контур кольору гравця (4 зсунуті копії-силуети з матеріалом `GUI/Text Shader`), поза зоною — червоні; заклинання — заливка `Disc` (під тілами) + чітке кільце `SpellRing` (вогонь — `Damage`, лікування — `Heal`) і маркери під цілями (`SpellArea.CollectInRadius` з тими самими параметрами, що `SpellCaster`; `MarkedTargets`); `SetupSpell(ring, fill, markers)` | `PlayerInputController.Update` → Track / Hide; `FeelBuilder` → Setup |
| `StartPanelView` | `Scripts/UI/StartPanelView.cs` | стартове меню: кнопки рівнів (порядок = `AIProfile[]`), рамка вибраного (`SetSelected`), «Грати»; `Bind(onLevel, onPlay)`, `Show/Hide`; E8-T5: `SetupFeel(feel)` — вибрана кнопка рівня «дихає» (`breathAmplitude/Speed`, unscaled); E8-T8: рівні як перемикач — невибрані приглушені (`menuUnselectedTint`), вибраний з рамкою | `UIManager`; створює `StartPanelBuilder` |
| `UIManager` | `Scripts/UI/UIManager.cs` | MonoBehaviour на `HUD`: `Setup(...)` — view-посилання (бутстрапер, + `VolumeSettingsView`); `Init(game, side, input, profiles, onPlay)` — підписки на `Energy.Changed`, `Deck.Changed`, `SelectionChanged`, `GameEvents.MatchEnded`, `Bind` кнопок, `Init` смуг HP і повзунків гучності; `ShowStartPanel()`; «Грати» → `onPlay(profiles[вибраний])`; `LateUpdate` (виняток, лише візуал) — таймер; Restart → `SceneManager.LoadScene` (той самий рівень); Меню → `MatchSettings.Clear` + перезавантаження; подія `ButtonClicked` на кожен клік для звуку (E5-T2); `OnDestroy` відписує статику. Нічого не рахує; E8-T3: `SetupBattleHud(BattleHudView)` — `ShowStartPanel` ховає HUD бою; картці передає частку накопиченої ціни; E8-T5: `SetupBattleHud(battleHud, fader)`; «Грати», «Ще раз», «Меню» — через `ScreenFader.FadeThrough` (дія посеред затемнення) | `HudBuilder` створює; `ArenaInstaller.Start` → Init; `AudioManager` слухає `ButtonClicked` |
| `VolumeSettingsView` | `Scripts/UI/VolumeSettingsView.cs` | повзунки «Музика»/«Звуки» (StartPanel): `Init()` читає PlayerPrefs (`MusicVol`, `SfxVol`, за замовчуванням 0,8), ставить повзунки й `AudioMixer.SetFloat(ключ, 20·log10 v)`, зберігає зміни; ключі = expose-параметри мікшера | `StartPanelBuilder` → Setup; `UIManager.Init` → Init |
| `TimerView` | `Scripts/UI/TimerView.cs` | `Format(timeLeft)` → «m:ss»; `Show(timeLeft, doubleRate)` — в останню хвилину червоний + «×2 енергія»; E8-T3: кольори з `GamePalette` (TextDark / Damage); E8-T7: `SetupRibbon(ribbon, normal, lastMinute, feel)` — в останню хвилину стрічка червона, текст `TextLight` з обведенням (червоний на жовтому мав контраст ≈ 2,3:1), пульс масштабу `timerPulse*` (unscaled) | `UIManager.LateUpdate`; `TimerViewTests` |
| `EnergyBarView` | `Scripts/UI/EnergyBarView.cs` | `Show(current, max)` → `Image.fillAmount` + ціле число; E8-T3: заповнення плавно наздоганяє ціль (≈ 0,2 с), число в «краплі» пульсує на максимумі | `UIManager` |
| `CardSlotView` | `Scripts/UI/CardSlotView.cs` | слот руки / наступна карта: `Show(card, affordable, selected)` (іконка, назва, ціна, затемнення, рамка), `Bind(onClick)` → `Clicked(index)` у рантаймі; `LateUpdate` — пульсація ±3 % (unscaled time), коли карту можна зіграти і вона не вибрана (E4-T8); E8-T3: `Show(card, affordable, selected, progress)` — без енергії сіра іконка й затемнення зверху на частку `1 − progress`; вибрана піднімається на 16 px, під курсором (`IPointerEnter/Exit`) — масштаб 1,05; плавність — експоненційне наближення за unscaled time; E8-T4: `SetupFeel(feel)`, `Reject()` — картка тремтить по X (`rejectDuration/Amplitude/Frequency`), ціна на мить `invalidColor`; E8-T7: недоступна — `iconDisabled` (сіра, не «оливкова» від множення tint) і приглушена крапля ціни; підйом вибраної 10 px; `Setup(..., costDrop)` | `UIManager` → `PlayerInputController.SelectCard` |
| `EndScreenView` | `Scripts/UI/EndScreenView.cs` | `TitleFor(outcome)` ПЕРЕМОГА/ПОРАЗКА/НІЧИЯ, `DetailsFor(p, e)` «Башти: a – b,  HP: x – y», `Show/Hide` (поява панелі 0,8 → 1 за 0,25 с у `LateUpdate` по unscaled time), `Bind(onRestart, onMenu)`, `RestartButton`, `MenuButton`; E8-T5: `SetupMoments(dim, buttons, confetti, feel)` — результат як «момент»: затемнення наростає (поразка темніше), панель з перехлестом (OutBack), рядок башт/HP набігає від нуля, при перемозі — конфеті, кнопки через `endButtonsDelay`; заголовок з обведенням: перемога золота, поразка червона, нічия світла; без FeelSettings — стара анімація 0,8 → 1; E8-T8: `SetupStats(values, stars)` — числа колонок «Ви; E8-T9: зірки — `ResultStars` (лише при перемозі; зароблені золоті) | ШІ» (башти, HP) набігають, `ReasonFor(outcome, player, enemy)` — причина в порядку `MatchRules.Evaluate` (фортеця → башти → HP → рівно), три зірки по черзі при перемозі (`endStarDelay/In`), нічия — колір `Player` | `UIManager`; `EndScreenViewTests` |
| `StructureHpBar` | `Scripts/UI/StructureHpBar.cs` | world-space смуга над спорудою (шар `WorldUI`): рамка Kenney Grey + заповнення Blue/Red `button_rectangle_flat` як Sliced-спрайти (9-slice межі 12 px з `SpriteImportRules.NineSliceBorders`), число HP — `TextMeshPro` 3D (шрифт HudFont, розмір 3,2); `Init()` підписує `Health.Damaged/Healed/Died`: `size.x` = ширина × Fraction з фіксованим лівим ребром (мінімум = висота), число = ⌈Current⌉, після смерті смуга ховається; E8-T3 (вигляд з `ArenaVisualBuilder`): смуга 0,5 т заввишки, рамка й заповнення — один сірий 9-slice, тонований чорнилом / кольором команди (`PlayerLight`, `Enemy`), число Russo One з обведенням | `ArenaVisualBuilder.BuildHpBars` → `Setup`; `UIManager.Init` → `Init` |
| `BattleHudView` | `Scripts/UI/BattleHudView.cs` | view (E8-T3): вузол `HUD/BattleHud` (бокові панелі бою) — `Init(game)` підписує `MatchStarted` (показати HUD, рівень з `MatchSettings.SelectedProfile`) і `TowerDestroyed` (рахунок з `GameManager.Snapshot(team).towersDestroyedByThisSide`), `SetVisible`; E8-T5: `SetupBanners(fight, finalMinute)` — «Бій!» на `MatchStarted`, «Остання хвилина — ×2 енергія» на `FinalMinuteStarted`; E8-T8: `SetupWorldBars(HpBars)` — смуги HP споруд у світі ховаються разом із HUD (у меню) | `HudBuilder` → Setup(score); `UIManager.Init` → Init; `UIManager.ShowStartPanel` → SetVisible(false) |
| `PauseView` | `Scripts/UI/PauseView.cs` | view (рецензія v1.2, P1-3): кнопки «Пауза» / «Далі» і «Меню» внизу лівої панелі. Пауза = `Time.timeScale` 0 (`BattleLoop` отримує `dt` 0) + затемнення `BattleHud/PauseOverlay` з написом «Пауза», яке ловить кліки по полю; «Меню» знімає паузу й викликає `UIManager.Menu`; `OnDestroy` повертає час до 1 | `HudBuilder` (`Setup`), `BattleHudView.Init(game, onMenu)` → `Bind` |
| `CardsPanelView` | `Scripts/UI/CardsPanelView.cs` | view: сторінка «Карти» в меню — комірка на кожну `CardData` (іконка, назва, ціна, характеристики); тексти заповнює `Show()` з даних через `CardInfoText`, тож зміна `.asset` одразу видна; «Назад» ховає | `CardsPanelBuilder` (`Setup`), `StartPanelView.Bind` (кнопка «Карти» → `Show`, `Bind`) |
| `CardInfoText` | `Scripts/UI/CardInfoText.cs` | чиста статична функція `Describe(CardData)` → рядки характеристик: військо — «Наземний / Літає ×N», HP, шкода / інтервал, дальність, швидкість, «Б'є: землю, повітря, споруди» (`Targets(TargetMask)`); заклинання — шкода й множник спорудам або лікування, радіус, затримка | `CardsPanelView.Show`; тести `CardInfoTextTests` (4) |
| `ScoreView` | `Scripts/UI/ScoreView.cs` | view (E8-T3): ліва панель — «Ви N» (синя стрічка), «ШІ N» (червона), «Рівень: …»; `Show(player, enemy)`, `ShowLevel(name)` | `BattleHudView` |
| `ResultStars` | `Scripts/UI/ResultStars.cs` | static (E8-T9): зірки результату — `Earned` (зруйнована фортеця = 3, інакше знищені башти), `Paint` (зароблені золоті), `Animate` (поява по черзі з перехлестом), `EndTime` | `EndScreenView`; `EndScreenViewTests` |
| `UiEase` | `Scripts/UI/UiEase.cs` | static (E8-T5): криві анімацій вигляду — `OutCubic`, `OutBack` (перехлест), `InCubic` | `BannerView`, `EndScreenView`, `ConfettiView` |
| `BannerView` | `Scripts/UI/BannerView.cs` | view (E8-T5): стрічка з текстом посеред екрана — `Play(text)`: поява з перехлестом, утримання, зникнення (FeelSettings, unscaled); логіку не затримує | `BattleHudView` |
| `ConfettiView` | `Scripts/UI/ConfettiView.cs` | view (E8-T5): конфеті перемоги з uGUI-шматочків кольорів палітри — конус угору, гравітація, обертання, згасання; розкид — `System.Random` з seed. uGUI, бо Overlay-Canvas поверх світу (частинки сцени були б під затемненням) | `EndScreenView.Show(PlayerWin)` |
| `ScreenFader` | `Scripts/UI/ScreenFader.cs` | view (E8-T5): повноекранне затемнення чорнилом (`fadeTime`, unscaled); сцена стартує темною й висвітлюється; `FadeThrough(action)` — затемнити → action → висвітлити; блокує кліки, повторний виклик ігнорує | `UIManager` (Грати / Ще раз / Меню) |
| `SpriteLoop` | `Scripts/Vfx/SpriteLoop.cs` | view (E8-T2): зациклена покадрова анімація декору світу — `Setup(frames, fps, phase)` з білдера, у `LateUpdate` міняє спрайт за `Time.unscaledTime` (світ живе й на екрані результату); зсув фази, щоб сусіди не рухались синхронно | `WorldDecorBuilder` (піна 8 к/с, дерева 5, вівці 8, камені 6) |
| `GamePalette` | `Scripts/UI/GamePalette.cs` | static-кольори арт-біблії `docs/ART-BIBLE.md` (E8-T1): вода, піна, трава, дорога, крона, гравець/ворог (основний і світлий), пергамент, дерево, золото-акцент, енергія, чорнило-контур, текст, удар, лікування; `Dim(alpha)` — затемнення чорнилом замість чорного. Hex знято з пікселів спрайтів Tiny Swords (`AgentScripts/PaletteSampler`) | поки ніхто (E8-T1 лише створює); білдери сцени/HUD і view-класи — з E8-T2…E8-T5; `AgentScripts/VisualAudit` |
| `MatchRulesData` | `Scripts/Match/MatchRulesData.cs` | SO правил матчу: `matchDuration`, `doubleRateAt`, `energyStart/Max`, `energyRateNormal/Fast` | `EnergyBank`; GameManager/MatchRules (E2-T3); `DefaultDataCreator` |
| `EnergyBank` | `Scripts/Match/EnergyBank.cs` | чистий клас енергії сторони: `Tick(dt, elapsed)` (0,5/с до `doubleRateAt`, далі 1/с; крок через межу ділиться), clamp до max, `Current`/`Whole`/`Max`, `CanAfford`, `TrySpend`, `event Changed`; `Wasted` — сума регенерації, що вперлась у стелю (E6-T1, метрика балансу; ранній return при `Current ≥ Max` знято, щоб її рахувати) | GameManager/EnergySystem тікає; CardPlayService і ШІ списують; HUD слухає; `EnergyBankTests` |
| `MatchOutcome`, `SideSnapshot` | `Scripts/Match/MatchResult.cs` | enum результату (None/PlayerWin/EnemyWin/Draw) і struct зрізу сторони: `towersDestroyedByThisSide`, `totalStructureHp`, `fortressAlive` | `MatchRules`, `GameManager`, `GameEvents.MatchEnded` |
| `MatchState` | `Scripts/Match/MatchState.cs` | enum стану матчу: Ready / Playing / Ended | `GameManager.State`, `BattleLoop.Update`, HUD/меню |
| `MatchRules` | `Scripts/Match/MatchRules.cs` | static чиста `Evaluate(player, enemy, timeUp)` — таблиця умов нижче | `GameManager.Tick`; `MatchRulesTests` |
| `GameManager` | `Scripts/Match/GameManager.cs` | MonoBehaviour + `ITickable` на `Systems`: `Init(rules, ctx, loop, playerDeck, enemyDeck, seed)` (Ready, створює `PlayerSide` обох сторін: `EnergyBank(rules)` + `Deck(cards, Random(seed))`, реєстрація в циклі), `Player`/`Enemy`/`GetSide(team)`, `StartMatch()` (Playing, `MatchStarted`), `Tick(dt)` — таймер, `Energy.Tick` обох сторін, `Snapshot(team)` ×2, `MatchRules.Evaluate`, при результаті → `Ended`, лог `Match ended: X`, `MatchEnded`; `TimeLeft` (сеттер для eval/тестів), `Elapsed`, `Outcome` | `ArenaInstaller.Start`; `BattleLoop`; HUD/ШІ; `GameManagerTests` |
| `PlayerSide` | `Scripts/Match/PlayerSide.cs` | зв'язка даних сторони: `Team`, `EnergyBank Energy`, `Deck Deck` | створює `GameManager.Init`; читають `CardPlayService`, `PlayerInputController`, HUD, ШІ |
| `DeployRules` | `Scripts/Match/DeployRules.cs` | static чисті правила розміщення: `IsInsideArena(cfg, point)`, `TryGetDeployLane(cfg, team, point, out lane)` (зони своєї половини, ворог — дзеркало), `ZoneFor(cfg, team, lane)` | `CardPlayService`; ШІ (E3); `DeployRulesTests` |
| `PlayResult` | `Scripts/Match/PlayResult.cs` | enum: Ok / NotEnoughEnergy / InvalidZone / MatchNotRunning | `CardPlayService`, `PlayerInputController.PlayRejected`, HUD |
| `CardPlayService` | `Scripts/Match/CardPlayService.cs` | звичайний клас, єдиний шлях зіграти карту для обох сторін: `TryPlay(side, handIndex, point)` — стан матчу → зона (Troop) чи арена (Spell) → `Energy.TrySpend` → `Deck.Play` → `Factory.SpawnCard` / `Spells.Cast` → `CardPlayed`; при відмові нічого не змінює | `PlayerInputController`, `AIController` (E3); `CardPlayServiceTests` |
| `BattleSimulator` | `Scripts/Match/BattleSimulator.cs` | звичайний клас (runtime-збірка): `static SimResult Run(SimConfig)` — headless-матч ШІ проти ШІ без Play і графіки: будує світ кодом (2 `LanePath` з waypoint-ами −12/−7/0/7/12, 6 `Tower`, `BattleLoop`, `UnitFactory.SetHeadless(true)`, `SpellCaster`, `GameManager`, `CardPlayService`, 2 `AIController`), крутить `loop.Step(dt)` до `Ended` (макс `matchDuration/dt + 1` кроків), рахує карти (`CardPlayed`) і спавни/смерті (`UnitSpawned`/`UnitDied`) по сторонах, `DestroyImmediate` усього в `finally`; `UnitRegistry.Clear` + `GameEvents.ClearAll` до і після | `SimulationTests`, звіт балансу (E6-T2), `AgentScripts/SimProbe.cs` |
| `SimConfig` | `Scripts/Match/SimConfig.cs` | дані симуляції: `deckA/deckB`, `profileA/profileB`, `rules`, `arena`, `tower`, `fortress`, `seed`, `dt = 0,05` (A = Team.Player, B = Team.Enemy) | `SimulationTests.DefaultConfig` збирає з `Data/` |
| `SimResult` | `Scripts/Match/SimResult.cs` | підсумок матчу: `outcome`, `duration`, `steps`, `SideSnapshot a/b` (башти, HP), `cardsA/B` (cardId → кількість), `spawnedA/B`, `diedA/B`, `structureDamageByA/B` (displayName юніта → шкода спорудам суперника, E6-T2), `wastedEnergyA/B`; `CsvHeader`/`CsvRow()` (роздільник «;», InvariantCulture), `Summary()` для логу | `BattleSimulator`, `SimulationTests.Run100Matches` → CSV, `BalanceReport` |
| `MatchSettings` | `Scripts/Match/MatchSettings.cs` | static вибір перед матчем, переживає перезавантаження сцени: `SelectedProfile` (null — показати меню), `UseScoreBrain` (з профілю), `Select(profile)`, `Clear()` | `UIManager` (Грати/Меню), `ArenaInstaller.Start`; `AIProfileTests` |
| `AIAction` | `Scripts/AI/AIAction.cs` | struct рішення: `wait`, `handIndex`, `point`, `score`, `reason`; `Wait(reason)`, `Play(...)` | `IAIBrain` → `AIController` |
| `IAIBrain` | `Scripts/AI/IAIBrain.cs` | інтерфейс мозку: `AIAction Decide(AIContext)` | `RandomBrain` (E3-T1), `ScoreBrain` (E3-T3); `AIController` |
| `UnitSnapshot` | `Scripts/AI/UnitSnapshot.cs` | struct знімка юніта: позиція, kind, hp/maxHp, ціна карти; `HpFraction`; `From(unit, costs)` | `AIContext`, оцінки E3-T2 |
| `AIContext` | `Scripts/AI/AIContext.cs` | знімок ситуації сторони: енергія, рука, час, `Own`/`Enemies` (`UnitSnapshot`), HP (поточне й максимум) і позиції башт/фортець обох сторін, `Config`; `OwnDefencePoint(lane)`, `LaneX(lane)`; `Build(self, opponent, arena, game)` з `UnitRegistry` + `ArenaContext` (ціни — з `Deck.Cards` обох колод) | `AIController`; мозки; `AIContextTests` |
| `RandomBrain` | `Scripts/AI/RandomBrain.cs` | базовий ШІ GDD: випадкова доступна карта, випадкова дорога; військо в `(lane.x ± 1; своя половина, |y| = 10)`; шкода — у найближчого ворога до своєї башти, лікування — у найпораненішого свого, без цілі → wait; `System.Random(seed)` | `AIController`; `RandomBrainTests` |
| `AIController` | `Scripts/AI/AIController.cs` | MonoBehaviour + `ITickable` на `Systems`: раз на `thinkInterval` → `AIContext.Build` → `Decide`; не-wait рішення виконується через `reactionDelay` (поки чекає — не думає) → `CardPlayService.TryPlay` (ті самі правила, що в гравця; `UnitFactory` не чіпає); лог лише при `showDebug`; `Decisions`/`Plays`/`LastAction`/`HasPending` | `ArenaInstaller.Start` → `Init(side, svc, brain, profile, game, arena, loop)`; `BattleLoop`; `AIControllerTests` |
| `AIProfile` | `Scripts/AI/AIProfile.cs` | SO параметрів ШІ: `thinkInterval`, `reactionDelay`, `randomNoise`, `seed`, ваги `defenseWeight`/`attackWeakLaneWeight`/`saveForBigCardWeight`/`spellClusterWeight`, `minClusterCountForSpell`, `minEnergyReserve`, `threatRadius`, `bigCardCost`, `siegeBonus` і `minHealCount` (E6-B1); рівень складності = інший набір цифр (E3-T4); E8-T5: `tagline` — підпис рівня в меню («думає повільно» / «збалансований» / «швидкий і точний»; задає `DefaultDataCreator`) | `ArenaInstaller`; `DefaultDataCreator` |
| `ThreatEvaluator` | `Scripts/AI/ThreatEvaluator.cs` | static: `LaneThreat(c, lane, radius)` — Σ cost × hpFraction × (1 + (radius − dist)/radius) по ворогах у radius від точки захисту дороги; `NeedsAntiAir(c, lane, radius)` | `ScoreBrain` (E3-T3); `ThreatEvaluatorTests` |
| `LaneAnalysis` | `Scripts/AI/LaneAnalysis.cs` | static: `WeakerEnemyLane(c)` (менше HP башти; знищена = 0; рівні → Left), `EnemyTowerHpFraction(c, lane)` | `ScoreBrain`; `ThreatEvaluatorTests` |
| `ClusterFinder` | `Scripts/AI/ClusterFinder.cs` | static: `BestCluster(units, radius, out center, out count, out totalCost)` — кожен юніт як центр, сусіди в radius, O(n²); найкращий за сумою цін, потім за кількістю | `ScoreBrain`; `ClusterFinderTests` |
| `ScoreHeuristics` | `Scripts/AI/ScoreHeuristics.cs` | static формули score (таблиця нижче): `Defense`, `CounterFit`, `Attack`, `Fireball`, `Heal`, `Save`, `CostPenalty`; точки `DefencePoint` (між баштою і загрозою), `AttackPoint` (біля мосту), `ClampIntoZone` | `ScoreBrain`; `ScoreBrainTests` |
| `ScoreBrain` | `Scripts/AI/ScoreBrain.cs` | покращений ШІ: кандидати = Wait + для кожної доступної карти оборона/атака по обох дорогах або заклинання в кластер; score через `ScoreHeuristics` × (1 ± `randomNoise`); найбільший виграє; кожен кандидат має `reason` | `AIController` (`ArenaInstaller` створює з `AIProfile` і `System.Random(seed + 2)`); `ScoreBrainTests` |
| `CardKind`, `SpellEffect` | `Scripts/Cards/CardKind.cs`, `SpellEffect.cs` | enum-и: тип карти (Troop/Spell), дія заклинання (Damage/Heal) | `CardData`, `SpellData`, CardPlayService/SpellCaster (E2-T5/E2-T6) |
| `CardData` | `Scripts/Cards/CardData.cs` | SO карти: `cardId`, `displayName`, `cost`, `icon`, `kind`, `unit`, `spawnCount`, `spawnSpread`, `spell` — без логіки; E8-T7: `iconDisabled` — сіра іконка недоступної карти (генерує `CardIconBuilder`) | `DeckData`, `Deck`; CardPlayService, HUD |
| `SpellData` | `Scripts/Cards/SpellData.cs` | SO заклинання: `effect`, `radius`, `delay`, `damage`, `buildingDamageMultiplier`, `heal` | `CardData.spell`; `SpellCaster` |
| `DeckData` | `Scripts/Cards/DeckData.cs` | SO колоди: `List<CardData> cards` (рівно `Deck.DeckSize` = 6; `OnValidate` попереджає) | PlayerSide / AIController → `new Deck(cards, rng)` |
| `SpellArea` | `Scripts/Cards/SpellArea.cs` | static чиста `CollectInRadius(center, radius, onlyTeam?, includeBuildings, all)` — живі цілі, край (−Radius) у радіусі, фільтр команди/споруд | `SpellCaster`; ШІ (E3-T2); `SpellAreaTests` |
| `PendingSpell` | `Scripts/Cards/PendingSpell.cs` | дані заклинання, що чекає затримки: `Spell`, `Caster`, `Point`, `TimeLeft` | `SpellCaster` |
| `SpellCaster` | `Scripts/Cards/SpellCaster.cs` | MonoBehaviour + `ITickable` на `Systems`: `Init(loop)`, `Cast(spell, team, point)` → `SpellCast` одразу, при `delay ≤ 0` спрацьовує миттєво, інакше у список; `Tick` відлічує, на спрацюванні Damage → вороги (юніти + споруди × `buildingDamageMultiplier`), Heal → свої юніти (`ITargetable.Heal`); `SpellResolved(hits)`. Без friendly fire, без GameObject-ів | `ArenaInstaller.Start` → Init, доступ через `ArenaContext.Spells`; CardPlayService/ШІ → Cast; `SpellTests` |
| `Deck` | `Scripts/Cards/Deck.cs` | чистий клас стану колоди (`Cards` — усі 6 для ШІ): тасування Фішера–Єйтса на `System.Random`, рука `CardData[4]` зі стабільними слотами, `Queue<CardData>` з 2; `Hand`, `NextInQueue`, `Play(i)` (зіграна → хвіст черги, голова черги → слот i; поганий індекс → `ArgumentOutOfRangeException`), `event Changed` | PlayerSide / AIController; CardPlayService; HUD; `DeckTests` |

## Подія → звук (E5-T2)
Логіка кидає `GameEvents`, `AudioManager` слухає і грає з `SoundLibrary` через пул 16 голосів (`VoiceLimiter`): копій одного звуку ≤ `maxSimultaneous`, пауза між однаковими ≥ `minInterval`, критичні звуки (джингли, руйнування, вибух) при повному пулі переривають найстаріший некритичний. Панорама `x/9 × 0,5`, варіант і pitch ±jitter — `System.Random(seed + 3)`.
| Подія | Звук (SoundId) | Де (панорама) | Група мікшера |
|---|---|---|---|
| `CardPlayed(team, card, point)` | CardPlayed | точка розіграшу | UI |
| `UnitSpawned(unit)` | Deploy | юніт | Combat |
| `AttackPerformed(attacker, target)` | ближній юніт → MeleeHit; дальній юніт → ArrowShot; `Tower` → TowerShot (`SoundRouting.ForAttack`) | атакувальник | Combat |
| `ProjectileHit(point, target)` | ArrowHit | точка влучання | Combat |
| `SpellCast` Damage | FireballCast | точка | Combat |
| `SpellResolved` Damage / Heal | FireballExplode / Heal | точка | Combat |
| `TowerDestroyed(tower)` | TowerDestroyed | башта | Combat |
| `UnitDied(unit)` | UnitDeath | юніт | Combat |
| `MatchEnded(outcome)` | Victory / Defeat / Draw | центр | UI |
| `PlayerInputController.PlayRejected` | Denied | центр | UI |
| `UIManager.ButtonClicked` | UiClick | центр | UI |

Перевірка E5-T2: бій 4×4 на правій дорозі 40 с — пік 4 голоси з 16 (лічильник у dev-панелі), консоль чиста. Прослуховування — користувач.

## Мікшер і звуки (E5-T1)
```
GameMixer (Audio/GameMixer.mixer)
 └─ Master
     ├─ Music        ← expose Volume → «MusicVol»  (слайдер музики, E5-T3)
     └─ SFX          ← expose Volume → «SfxVol»    (слайдер ефектів)
         ├─ Combat   (удари, постріли, заклинання, руйнування, поява, смерть)
         └─ UI       (кліки, відмова, джингли результату)
```
| SoundId | Кліпи (Kenney, CC0) | volume | Примітка |
|---|---|---|---|
| CardPlayed | RPG Audio `bookFlip1..3` | 0,8 | перегортання карти |
| Deploy | Impact `footstep_grass_000..004` | 0,7 | поява юніта на траві |
| MeleeHit | Impact `impactMetal_medium_000..004` | 0,8 | меч об щит |
| ArrowShot | RPG Audio `drawKnife1..3` | 0,6 | свист |
| ArrowHit | Impact `impactWood_light_000..004` | 0,7 | стріла в ціль |
| FireballCast | RPG Audio `cloth1..4` | 0,8 | «вжух» |
| FireballExplode | Impact `impactMining_000..004` | 1,0 | вибух |
| Heal | Jingles `jingles_PIZZI00` | 0,7 | коротка арфа |
| TowerShot | Impact `impactPunch_medium_000..004` | 0,6 | глухий постріл башти |
| TowerDestroyed | Impact `impactPlate_heavy_000..004` | 1,0 | обвал |
| UnitDeath | Impact `impactSoft_heavy_000..004` | 0,7 | падіння |
| UiClick | UI Audio `click1..5` | 0,8 | кнопки й карти |
| Denied | RPG Audio `metalLatch` | 0,8 | не вистачає енергії / не та зона |
| Victory / Defeat / Draw | Jingles `jingles_STEEL00` / `jingles_STEEL16` / `jingles_NES00` | 1,0 | джингли результату — прослухати й за потреби замінити в E5-T2 |

SFX: pitchJitter 0,06, maxSimultaneous 4, minInterval 0,04 с; джингли: без розкиду, 1 копія, 0,5 с. Музика (CC BY 4.0, атрибуція в ASSETS.md і титрах): бій — «Thatched Villagers», остання хвилина — «Five Armies» (Kevin MacLeod, incompetech). Потік (E5-T3, `MusicPlayer`): меню — бойовий трек × 0,5 → `MatchStarted` — той самий трек до 1,0 → `FinalMinuteStarted` (180 с) — крос-фейд 2 с на «Five Armies» → `MatchEnded` — фейд-аут 1 с, далі джингл результату від `AudioManager`. Повзунки «Музика»/«Звуки» у меню → `MusicVol`/`SfxVol` мікшера (20·log10), збереження в PlayerPrefs.

## Подія → ефект (E4-T7)
VFX — лише представлення: `VfxManager` слухає `GameEvents` і ставить префаби з `VfxLibrary`; логіка (`Unit`, `Tower`, `SpellCaster`, `Projectile`) про ефекти не знає. Без `VfxManager` (тести, headless) усе працює так само.
| Подія | Хто кидає | Ефект | Де | Тривалість |
|---|---|---|---|---|
| `AttackPerformed(attacker, target)` | `Unit.TickAttacking`, `Tower.Tick` | ближній юніт (`!Data.isRanged`) → `Vfx_MeleeHit`; башта → `Vfx_ProjectileHit`; дальній юніт — нічого (чекає `ProjectileHit`) | ціль + 0,4 вгору | 0,3 с |
| `ProjectileHit(point, target)` | `Projectile.Tick` | `Vfx_ProjectileHit` | точка влучання | 0,25 с |
| `SpellCast(spell, team, point)` | `SpellCaster.Cast` | Damage з `delay > 0` → `Vfx_Fireball_Projectile`: `startLifetime` = `delay`, швидкість вниз = 6 / `delay` → вибух збігається з `SpellResolved` | point + 6 вгору | `delay` (0,6) |
| `SpellResolved(spell, team, point, hits)` | `SpellCaster.Resolve` | Damage → `Vfx_Fireball_Explosion` (кадри Explosions, діаметр 5 = 2 × радіус 2,5; дим); Heal → `Vfx_Heal` (30 зелених сердець у колі радіуса 3, пливуть угору) | point | 0,6 + 1,2 с / 1 с |
| `TowerDestroyed(tower)` | `Tower.OnDied` | `Vfx_TowerDestroyed` (вибух 4, дим 2 с, 12 уламків з гравітацією) | башта + 1 вгору | 2 с |
| `UnitSpawned(unit)` | `Unit.Init` | `Vfx_Deploy` (пил) | позиція юніта | 0,4 с |
| `UnitDied(unit)` | `Unit.OnDied` | `Vfx_UnitDeath` (хмарка) | юніт + 0,4 | 0,5 с |
| — (без події) | `UnitFactory.SpawnProjectile` | стріла Tiny Swords `Arrow_0_0` ×0,5 з `ProjectileView` (поворот за польотом) + дочірній `Vfx_ArrowTrail` (слід за відстанню) | снаряд | політ |

Ліміт: не більше `VfxLibrary.maxActive` (40) живих ефектів — нові пропускаються, поки старі не знищаться (`Destroy(go, тривалість + 0,2 с)`). Усі системи — `TextureSheetAnimation` у режимі Sprites (кадри Tiny Swords або один спрайт Kenney), матеріал URP `Sprite-Unlit-Default`, шар `Vfx`; спрайти однієї системи — з однієї текстури (вимога Unity), тому дим/уламки — дочірні системи.

## Логіка ↔ вигляд юніта (E4-T3)
Логіка нічого не знає про анімацію: `Unit`/`UnitCombat` нараховують шкоду за таймером і кидають події; `UnitView` лише слухає й показує. Тому headless-симулятор (E6) і EditMode-тести працюють без префабів (квадрати), а зміна графіки не чіпає правила.
```
GameObject "Воїн_Player" (корінь, під Units)        ← логіка: Unit (ITargetable, ITickable), Health
 └─ "View" = Prefabs/Units/Warrior_Player            ← вигляд: UnitView
     ├─ "Body"   SpriteRenderer (шар Units/Air) + Animator (Art/Animators/Warrior_Player.controller)
     └─ "Shadow" SpriteRenderer (Shadows.png, колір команди, order −1)

Unit.State == Moving ──LateUpdate──► Animator.IsMoving (bool)            Idle ⇄ Run (без exit time)
GameEvents.AttackPerformed(unit, target) ──► Animator.Attack (trigger)   AnyState → Attack → Idle (після exit time); Дрон: + ривок Body 0,15 т
GameEvents.UnitDied(unit) ──► Animator.Dead (trigger)                    AnyState → Dead (без виходу); об'єкт зникає через 0,5 с (Unit)
Δx руху / цілі ──► SpriteRenderer.flipX (спрайти паку дивляться праворуч)
```
Кліпи й контролери генерує `UnitAnimationGenerator` з `SliceConfig.rows` (рядок → animName), тому новий юніт зі старого паку = запис у `UnitVisualSpec.All` + Generate Animations, без Animator-вікна. Дані вигляду (масштаб, tint, швидкість) — лише в `UnitVisualSpec`; у `UnitData` тільки посилання на префаби.

## Стани юніта (Unit.Tick, state machine)
```mermaid
stateDiagram-v2
    direction LR
    [*] --> Moving : Unit.Init
    Moving --> Attacking : ціль є і InRange
    Attacking --> Moving : ціль зникла або далеко
    Moving --> Dead : Health.Died
    Attacking --> Dead : Health.Died
    Dead --> [*] : Destroy через 0,5 с
    note left of Moving
        Combat.Evaluate кожен Tick
        цілі нема - крок дорогою (GetLaneDestination)
        ціль далеко - крок до цілі (GetChaseDestination, міст для Ground)
    end note
    note right of Attacking
        Combat.TryAttack(dt) за кулдауном
        ближній - TakeDamage, дальній - Projectile
        GameEvents.RaiseAttack
    end note
    note right of Dead
        Unregister з UnitRegistry і BattleLoop
        GameEvents.RaiseUnitDied
    end note
```
Те саме детальніше (текстова схема):
```
                 ┌──────────────────────────────────────────────────────────────┐
                 │  Moving                                                      │
  Init ─────────►│  d = Combat.Evaluate(pos, radius, dt)                        │
                 │  d.Target == null → крок дорогою (GetLaneDestination)        │
                 │  d.Target != null, !InRange → крок до цілі (GetChaseDestination, міст для Ground)
                 └───────────────┬──────────────────────────────▲──────────────┘
          d.Target != null && d.InRange                  d.Target == null || !d.InRange
                                 ▼                                               │
                 ┌───────────────────────────────────────────────────────────────┐
                 │  Attacking                                                    │
                 │  Combat.TryAttack(dt) → ближній: target.TakeDamage(damage)    │
                 │                        дальній: Projectile (Factory або Create)│
                 │  GameEvents.RaiseAttack(this, target)                         │
                 └───────────────────────────────────────────────────────────────┘
     Health.Died (з будь-якого стану) ──► Dead: Unregister(UnitRegistry, BattleLoop), сірий, RaiseUnitDied, Destroy(0,5 с) у Play
```
Перевибір цілі — всередині `UnitCombat.Evaluate` (раз на 0,25 с; мертву/далеку ціль відпускає одразу). Без корутин: усе на `dt`.

## Події
Логіка кидає події, представлення (звук, VFX, UI) і статистика симулятора підписуються. Слухачі `GameEvents` підписуються в `Init()` ПІСЛЯ `GameEvents.ClearAll()` в `ArenaInstaller.Start` — тому підписка до цього моменту губиться (див. «Де шукати баг»).

| Подія | Хто кидає | Сигнатура | Коли | Хто слухає |
|---|---|---|---|---|
| `Health.Damaged` | `Health.TakeDamage` | `Action<Health, float>` — (health, фактично знятий урон) | після кожного удару по живому; урон обрізано до `Current` (overkill не «йде в мінус») | `UnitHpBar`, `StructureHpBar`, `SpriteFeedback` (спалах), `DamageNumbers` (числа: споруди завжди, юніти — лише від заклинань) |
| `Health.Healed` | `Health.Heal` | `Action<Health, float>` — (health, фактично відновлене HP) | лише живому і лише якщо щось відновлено (не вище `Max`) | `UnitHpBar`, `StructureHpBar` |
| `Health.Died` | `Health.TakeDamage` | `Action<Health>` | рівно один раз, коли HP впало до 0 (далі мертвий ігнорує урон і Heal) | власник `Unit` / `Tower` (стан Dead, зняття з реєстру й циклу), `TowerView` (зруйнована картинка), `UnitHpBar` / `StructureHpBar` (сховати) |
| `EnergyBank.Changed` | `EnergyBank` (`Tick` / `TrySpend`) | `Action<float>` — нове `Current` | лише при фактичній зміні (на стелі не кидається) | `UIManager` → `EnergyBarView`, доступність карт |
| `Deck.Changed` | `Deck.Play` | `Action` | після кожного розіграшу (рука й черга змінилися) | `UIManager.RefreshCards` → `CardSlotView` |
| `PlayerInputController.SelectionChanged` | `SelectCard` / `ClearSelection` | `Action<int>` — індекс вибраної карти (−1 — нічого) | зміна вибору | `UIManager` (рамка слота) |
| `PlayerInputController.PlayRejected` | `TryPlayAt` | `Action<PlayResult>` | `TryPlay` повернув не `Ok` | `AudioManager` (звук відмови), `UIManager` → `CardSlotView.Reject` (тремтіння) |
| `GameEvents.AttackPerformed` | `Unit` (стан Attacking), `Tower.Tick` | `Action<object, ITargetable>` — (атакувальник, ціль) | після удару / пуску снаряда | `UnitView` (анімація атаки), `AudioManager`, `VfxManager`, `BattleSimulator` (шкода по спорудах) |
| `GameEvents.ProjectileHit` | `Projectile.Tick` після `TakeDamage` | `Action<Vector2, ITargetable>` — (точка влучання, ціль) | влучання снаряда | `AudioManager`, `VfxManager` (іскри) |
| `GameEvents.TowerDestroyed` | `Tower` (за `Health.Died`) | `Action<Tower>` | рівно один раз на споруду | `AudioManager`, `VfxManager`, `CameraShake`, `BattleHudView` (рахунок). Кінець матчу — НЕ через подію: `GameManager.Tick` щокроку читає `Snapshot` |
| `GameEvents.UnitSpawned` | `Unit.Init` | `Action<ITargetable>` | після реєстрації | `AudioManager`, `VfxManager` (поява), `BattleSimulator` (лічильник), `DamageNumbers` (підписка на Health юніта) |
| `GameEvents.UnitDied` | `Unit` (за `Health.Died`) | `Action<ITargetable>` | смерть юніта | `UnitView` (анімація смерті), `AudioManager`, `VfxManager`, `BattleSimulator` |
| `GameEvents.MatchStarted` | `GameManager.StartMatch` | `Action` | старт таймера | `MusicPlayer` (бойовий трек), `BattleHudView` (показ HUD, банер «Бій!», рівень) |
| `GameEvents.FinalMinuteStarted` | `GameManager.Tick`, коли `Elapsed ≥ doubleRateAt` (180 с) | `Action` | рівно раз за матч | `MusicPlayer` (трек останньої хвилини), `BattleHudView` (банер «Остання хвилина — ×2 енергія») |
| `GameEvents.MatchEnded` | `GameManager.End` (з `Tick`) | `Action<MatchOutcome>` | один раз, коли `MatchRules.Evaluate` ≠ None | `UIManager` (екран результату), `AudioManager` (джингл), `MusicPlayer` (затухання) |
| `GameEvents.SpellCast` | `SpellCaster.Cast` | `Action<SpellData, Team, Vector2>` | одразу при застосуванні | `AudioManager`, `VfxManager` (снаряд фаєрбола) |
| `GameEvents.SpellResolved` | `SpellCaster.Resolve` | `Action<SpellData, Team, Vector2, int hits>` | на спрацюванні (через `delay`) | `AudioManager`, `VfxManager` (вибух / лікування), `DamageNumbers` (числа юнітів), `CameraShake` (фаєрбол) |
| `GameEvents.CardPlayed` | `CardPlayService.TryPlay` | `Action<Team, CardData, Vector2>` | після списання енергії і спавну/заклинання | `AudioManager`, `BattleSimulator` (використання карт) |

## Дані (ScriptableObject)
| SO | Папка | Поля (ключові) | Хто читає |
|---|---|---|---|
| `UnitData` (`Warrior/Archer/Golem/Drone.asset`) | `Data/Units/` | displayName, kind (Ground/Air), maxHp, damage, attackInterval, attackRange, sightRange, moveSpeed, bodyRadius, targets, isRanged, projectileSpeed, visualPrefabPlayer, visualPrefabEnemy (ставить `UnitPrefabBuilder`; `DefaultDataCreator` їх не чіпає); вигляд (E4-T6): visualScale (Воїн 1,0; Лучник 0,9; Голем 1,7; Дрон 0,8), visualHeight (Дрон 0,6), tintPlayer/tintEnemy (Голем сіро-кам'яний, Дрон блакитний/червонуватий; решта білий) | Unit, UnitCombat, UnitMovement, UnitFactory, UnitPrefabBuilder |
| `TowerData` (`Tower.asset`, `Fortress.asset`) | `Data/Towers/` | displayName, isFortress, maxHp, damage, attackInterval, attackRange, bodyRadius, targets; вигляд (E4-T5): spritePlayer/spriteEnemy/spriteDestroyed (Tiny Swords `Tower_{Blue,Red,Destroyed}` 128×256 / `Castle_*` 320×256), visualScale 0,8 / 0,75 → 1,6×3,2 т / 3,75×3 т | Tower, ArenaBootstrapper (спрайт View), TowerView |
| `ArenaConfig` (`ArenaConfig.asset`) | `Data/` | width/height, riverMinY/MaxY, bridgeLeftX/RightX, leftLaneX/rightLaneX, playerLeftTower/RightTower/Fortress, playerLeft/RightDeployZone (Rect), showDebug (= false з E6-T4) | ArenaBootstrapper, UnitMovement, CardPlayService, AIController |
| `MatchRulesData` (`MatchRules.asset`) | `Data/` | matchDuration 240, doubleRateAt 180, energyStart 5, energyMax 10, energyRateNormal 0,5, energyRateFast 1 | EnergyBank, GameManager, MatchRules |
| `CardData` (`Warrior/Archer/Golem/Drone/Fireball/Heal.asset`) | `Data/Cards/` | cardId, displayName, cost, icon, kind, unit, spawnCount, spawnSpread, spell | Deck, CardPlayService, HUD |
| `SpellData` (`Fireball.asset`: Damage, 2,5, 0,6 с, 350, ×0,4; `Heal.asset`: Heal, 3,0, 0 с, +350) | `Data/Spells/` | effect, radius, delay, damage, buildingDamageMultiplier, heal | SpellCaster |
| `DeckData` (`PlayerDeck.asset`, `EnemyDeck.asset` — усі 6 карт) | `Data/Decks/` | cards (рівно 6) | PlayerSide, AIController |
| `AIProfile` (`AI/Easy.asset`, `Normal.asset`, `Hard.asset`) | `Data/AI/` | Easy «Легко»: RandomBrain, interval 2,0, delay 1,5, noise 0,6; Normal «Нормально»: ScoreBrain, interval 1,0, delay 0,7, noise 0,25, ваги 1, reserve 1; Hard «Складно»: ScoreBrain, interval 0,5, delay 0,2, noise 0,05, ваги 1,3, reserve 0. Спільне: minClusterCountForSpell 3, threatRadius 8, bigCardCost 5, seed 0 | ArenaInstaller → AIController, ScoreBrain; `AIProfileTests` |
| `SliceConfig` (`Art/SliceConfig.asset`, клас в `_Game.Editor`) | `Data/Art/` | 10 аркушів Tiny Swords: Warrior_{Blue,Red} 192 (8 рядків), Archer_{Blue,Red} 192 (7 рядків), Dead 128 (2), Explosions 192, Fire 128, Foam 192, Tilemap_Flat 64, Bridge_All 64 | `SpriteSheetSlicer`, `SpriteImportRules`, E4-T3 |
| `VfxLibrary` (`Vfx/VfxLibrary.asset`) | `Data/Vfx/` | 9 префабів `Prefabs/Vfx/`, maxActive 40, fireballDropHeight 6 | `VfxManager`, `UnitFactory` (arrowTrail через бутстрапер) |
| `SoundLibrary` (`Audio/SoundLibrary.asset`) | `Data/Audio/` | 16 `SoundEntry` (див. таблицю «Мікшер і звуки»), `musicBattle` = Thatched_Villagers, `musicLastMinute` = Five_Armies | AudioManager (E5-T2), MusicPlayer (E5-T3) |
| `MusicSet` (`Audio/MusicSet.asset`) | `Data/Audio/` | menuTrack = battleTrack = «Thatched Villagers», finalTrack = «Five Armies», fade 2, endFade 1, menuVolume 0,5 | `MusicPlayer` |

Стартові значення (§Р4, §Р6) задає `DefaultDataCreator.CreateAll()`; після зміни цифр у GDD правити його і перезапускати меню. bodyRadius: Воїн 0,35, Башта 0,75, Фортеця 1,0 (рішення E1-T1).

## Колода (§5: 6 карт, 4 в руці, 2 в черзі)
```
new Deck(6 карт, System.Random seed)        тасування → [H0 H1 H2 H3 | Q0 Q1]
рука (слоти 0..3, індекс стабільний):  [H0] [H1] [H2] [H3]
черга (Queue):                          Q0 → Q1

Play(1):  зіграна H1 → у кінець черги;  голова черги Q0 → у слот 1
рука:                                   [H0] [Q0] [H2] [H3]
черга:                                  Q1 → H1
```
Шість розіграшів поспіль (слоти 0,1,2,3,0,1) грають кожну карту рівно раз і повертають чергу до початкового порядку. Рука завжди повна: заміна в слот відбувається в тому ж `Play`, без «порожніх» слотів і без затримки добору.

## Шари тайлмапу (E4-T4)
Тайлмап — лише картинка: річку, мости й зони логіка далі бере з `ArenaConfig`. Усе генерує `ArenaTilemapBuilder` з `ArenaCells` (конфіг → клітинки) і `TerrainEdges` (сусіди → варіант тайла); тайли — `TileAssetBuilder` з нарізки E4-T2.
| Tilemap | Sorting | Що лежить | Правило заповнення |
|---|---|---|---|
| `Water` | Ground −10 | `Water` 64 px | прямокутник арени + 3 тайли з усіх боків; далі — фон камери того ж кольору |
| `Ground` | Ground 0 | `Flat_r_c` трава (колонки 0–3) | кожна клітинка арени, крім річки; край/кут/смужка за 4 сусідами (`TerrainEdges.Pick`): біля води поза ареною і біля річки — краї з темним контуром |
| `Roads` | Ground 1 | `Flat_r_c+5` пісок (колонка 8), `Bridge_1_0/2_0/3_0` | пісок у колонці `floor(laneX)` на всю висоту, крім річки, кінці заокруглені; міст — 3 колонки × 2 рядки річки, верхній/нижній кінець прольоту |
| `Decor` | Decor −1 | `Deco_01..17`, пучки `Flat_0_4` | `ArenaDecorBuilder`: seed 20261108, 7 % на вільній клітинці половини гравця, дзеркало на ворога; не ближче 1 клітинки до дороги, 2,5 до споруд, 1 рядка до річки; у зонах розміщення — лише пучки трави (10 %) |

Повторний Build Arena дає той самий тайлмап (seed фіксований). Інший рельєф арени = інший `ArenaConfig` (ширина, річка, дороги) без правки коду.

## Схема арени (§Р4, генерує `ArenaBootstrapper`)
1 world unit = 1 тайл. Центр (0; 0), x ∈ [−9; 9], y ∈ [−16; 16]. Гравець знизу, ворог зверху — усі координати ворога = `ArenaConfig.Mirror` (y → −y).
```
 y=+16  ┌──────────────────────────────────┐   Team.Enemy (червоні)
 y=+13  │            E_Fortress 3×3        │   (0; +13)
 y=+12  │   WP_4 ·                  · WP_4 │
 y=+9,5 │  E_Tower_L 2×2     E_Tower_R 2×2 │   (±5,5; +9,5)
 y=+7   │   WP_3 ·                  · WP_3 │
 y=+1   ├───┬═══╕────────────────╒═══┬───┤   річка y ∈ [−1; 1]
 y=0    │   │ L │     River      │ R │   │   мости x = ±5,5 (3×2), WP_2 на мостах
 y=−1   ├───┴═══╛────────────────╘═══┴───┤
 y=−7   │   WP_1 ·                  · WP_1 │
 y=−9,5 │  P_Tower_L 2×2     P_Tower_R 2×2 │   (±5,5; −9,5)
 y=−12  │   WP_0 ·                  · WP_0 │
 y=−13  │            P_Fortress 3×3        │   (0; −13)
 y=−16  └──────────────────────────────────┘   Team.Player (сині)
        x=−9     x=−5,5      x=0      x=+5,5     x=+9
```
- Дороги: x = ±5,5 (тайлмап `Roads`: пісок 1 тайл завширшки, колонки −6 і 5; у логіці ширини дороги немає — лише x). Waypoint-и `WP_0..4` лежать на дорозі (y = −12, −7, 0, 7, 12); гравець іде WP_0 → WP_4, ворог навпаки.
- Зони розміщення гравця: x ∈ [−8; −3] і [3; 8], y ∈ [−15; −2] (`ArenaConfig.playerLeft/RightDeployZone`); ворога — дзеркально.
- Камера: ортографічна, size 16,5, позиція (0; 0; −10), фон кольору води (0,278; 0,671; 0,663) — за межами 3 тайлів води. Sorting Layers знизу вгору: Default, Ground (вода −10, трава 0, дороги/мости 1), Decor (декор −1, зони 0), Buildings (з E4-T9 не використовується — споруди на Units, щоб сортуватися по Y разом з юнітами), Units (споруди, наземні юніти, тіні −1), Air, Vfx, WorldUI. На `Renderer2D.asset` — Transparency Sort Axis (0; 1; 0) (E4-T4). Pixel Perfect Camera не використовується: арена 32 т × PPU 64 = 2048 px заввишки, у 1080p це масштаб 0,53 — менше 1, PPC так не вміє (рішення E4-T9).
- Ієрархія сцени: `Main Camera`, `Arena` (Grid) `/{Water, Ground, Roads, Decor}` (Tilemap + TilemapRenderer), `Lanes/{Lane_Left, Lane_Right}/WP_0..4`, `Structures/{P_Tower_L, P_Tower_R, P_Fortress, E_Tower_L, E_Tower_R, E_Fortress}`, `DeployZones/{Zone_L, Zone_R}` (сховані), `EventSystem` (`InputSystemUIInputModule`), `Units` (контейнер спавну), `HpBars/HpBar_*` (`StructureHpBar`), `HUD` (Canvas: `TimerText`, `EnergyBar`, `CardSlot_0..3`, `NextCard`, `EndScreen`, `StartPanel`; `UIManager`), `Systems` (`BattleLoop` + `ArenaInstaller` + `GameManager` + `SpellCaster` + `UnitFactory` + `PlayerInputController` + `AIController` + `DebugSpawnPanel`).
- **Правило руху дорогою** (`UnitMovement.GetLaneDestination`): юніт стартує з найближчого waypoint-а (якщо той уже позаду по ходу — з наступного) і йде по них по черзі (гравець `WP_0→WP_4`, ворог навпаки). Якщо наступний waypoint лежить *далі* за ціль дороги по осі ходу (для башти на y = 9,5 це `WP_4`, y = 12) — іде прямо до цілі. Після смерті башти ціль — фортеця (y = 13), тому `WP_4` знову актуальний.
- **Правило мостів** (`UnitMovement.ViaBridge`): наземний юніт, у якого `sign(pos.y) ≠ sign(target.y)` і який не стоїть у смузі річки (`riverMinY ≤ y ≤ riverMaxY`), іде спершу на міст своєї дороги (`ArenaContext.GetBridge`); `Air` — навпростець. Під час руху по waypoint-ах правило не потрібне (`WP_2` і є міст), воно для прямого ходу до цілі.

## Потік «клік → TryPlay → спавн» (E2-T6)
Гравець грає карту військ (E7-T1):
```mermaid
sequenceDiagram
    actor P as Гравець
    participant Slot as CardSlotView
    participant UI as UIManager
    participant In as PlayerInputController
    participant CPS as CardPlayService
    participant GM as GameManager
    participant EB as EnergyBank
    participant D as Deck
    participant F as UnitFactory
    participant U as Unit
    participant GE as GameEvents
    P->>Slot: клік по карті i
    Slot->>UI: onClick(i)
    UI->>In: SelectCard(i)
    In-->>UI: SelectionChanged(i), рамка слота
    In->>In: DeployZoneHighlighter.SetVisible(true)
    P->>In: ЛКМ по полю (Update, Mouse.current)
    In->>In: ScreenToWorldPoint, не над UI
    In->>CPS: TryPlay(side, i, world)
    CPS->>GM: State
    alt State не Playing
        CPS-->>In: MatchNotRunning
    else точка поза своєю зоною (DeployRules.TryGetDeployLane)
        CPS-->>In: InvalidZone
    else EB.TrySpend(cost) повернув false
        CPS-->>In: NotEnoughEnergy
    else усе гаразд
        CPS->>EB: TrySpend(cost)
        EB-->>UI: Changed(current), смуга енергії
        CPS->>D: Play(i), зіграна карта йде в хвіст черги
        D-->>UI: Changed, RefreshCards
        CPS->>F: SpawnCard(card, team, lane, world)
        F->>U: Init(data, team, lane, loop, ctx) × spawnCount
        U->>U: UnitRegistry.Register, BattleLoop.Register
        U->>GE: RaiseUnitSpawned(unit), звук і VFX появи
        CPS->>GE: RaiseCardPlayed(team, card, world), звук карти
        CPS-->>In: Ok
    end
    alt Ok
        In->>In: ClearSelection, зони сховано
    else відмова
        In->>In: PlayRejected(result) для AudioManager (звук відмови), вибір лишається
    end
```
Для заклинання замість `UnitFactory.SpawnCard` — `SpellCaster.Cast(spell, team, world)` (точка — будь-де на арені, `DeployRules.IsInsideArena`).
Текстова схема того самого:
```
HUD (E2-T7) ──SelectCard(i)──▶ PlayerInputController ──SetVisible(Troop?)──▶ DeployZoneHighlighter
                                      │ Update: Mouse.current.leftButton.wasPressedThisFrame,
                                      │         не над UI (EventSystem.IsPointerOverGameObject)
                                      │ world = Camera.ScreenToWorldPoint(mouse.position)
                                      ▼
                               TryPlayAt(world) ──▶ CardPlayService.TryPlay(side, i, world)
                                                         │ 1. GameManager.State == Playing?      ні → MatchNotRunning
                                                         │ 2. Troop: DeployRules.TryGetDeployLane  ні → InvalidZone
                                                         │    Spell: DeployRules.IsInsideArena     ні → InvalidZone
                                                         │ 3. side.Energy.TrySpend(cost)           ні → NotEnoughEnergy
                                                         │ 4. side.Deck.Play(i)   (зіграна → хвіст черги)
                                                         │ 5. Troop → UnitFactory.SpawnCard(card, team, lane, world)
                                                         │    Spell → SpellCaster.Cast(spell, team, world)
                                                         │ 6. GameEvents.RaiseCardPlayed(team, card, world)
                                                         ▼
                                 Ok → ClearSelection (зони сховано)   |   відмова → PlayRejected(result), вибір лишається
```
ШІ (E3) викликає той самий `CardPlayService.TryPlay` зі своєю `PlayerSide` — правила зон і енергії спільні.

## UI-шар (E2-T7): хто що слухає
UI нічого не рахує: логіка кидає події, `UIManager` роздає дані view-класам, view лише малюють. Усе створює `HudBuilder`, посилання проставляє бутстрапер (без `Find*`).

| View | Об'єкт у сцені | Слухає | Показує / робить |
|---|---|---|---|
| `UIManager` | `HUD` (Canvas) | `EnergyBank.Changed`, `Deck.Changed`, `PlayerInputController.SelectionChanged`, `GameEvents.MatchEnded`; `LateUpdate` для таймера | роздає дані нижче; клік слота → `PlayerInputController.SelectCard(i)`; Restart → `SceneManager.LoadScene` |
| `TimerView` | `HUD/BattleHud/LeftPanel/TimerText` | `GameManager.TimeLeft`, `IsDoubleRate` (через `LateUpdate`) | «3:59»; останню хвилину — червона стрічка, світлий текст, «×2», пульс (E8-T7) |
| `EnergyBarView` | `HUD/BattleHud/RightPanel/EnergyBar` | `EnergyBank.Changed` (через UIManager) | `fillAmount = Current / Max`, ціле число |
| `CardSlotView` ×4 + `NextCard` | `HUD/BattleHud/RightPanel/CardSlot_0..3`, `…/NextCard` | `Deck.Changed`, `Energy.Changed`, `SelectionChanged` (через UIManager) | назва, ціна, затемнення (`!CanAfford`), рамка (вибрана); `Button` → `SelectCard(i)` |
| `EndScreenView` | `HUD/EndScreen` (прихований) | `GameEvents.MatchEnded` (через UIManager) | Victory / Defeat / Draw, «Башти: a – b,  HP: x – y», `RestartButton` (той самий рівень), `MenuButton` |
| `StartPanelView` | `HUD/StartPanel` (показується, поки `MatchSettings.SelectedProfile == null`) | кліки кнопок (через UIManager) | назва гри, рівні з рамкою вибраного, «Грати» → `ArenaInstaller.StartMatchWith` |
| `StructureHpBar` ×6 | `HpBars/HpBar_*` (world, шар `WorldUI`) | `Health.Damaged`/`Healed` своєї споруди | заповнення = `Health.Fraction`, ліве ребро на місці |
| `DeployZoneHighlighter` | `DeployZones` | прямий виклик `PlayerInputController.SetVisible` | зони, поки вибрано Troop-карту |
| `BattleHudView` + `ScoreView` (E8-T3) | `HUD/BattleHud`, `…/LeftPanel` | `GameEvents.MatchStarted`, `TowerDestroyed` | показ HUD бою на старті (у меню схований), «Ви N / ШІ N» знищених башт, «Рівень: …» |

## AI-шар (E3-T1)
```
BattleLoop ─Tick(dt)─▶ AIController (сторона Enemy, таймер thinkInterval з AIProfile)
                            │ AIContext.Build(self, opponent, arena, game)
                            │   ← UnitRegistry (живі Unit → UnitSnapshot: позиція, kind, hp, ціна з Deck.Cards)
                            │   ← ArenaContext (HP/позиції башт і фортець), PlayerSide (енергія, рука), GameManager (час)
                            ▼
                      IAIBrain.Decide(ctx) ──▶ AIAction { wait | handIndex, point, reason }
                            │ RandomBrain: випадкова карта з cost ≤ energy, випадкова дорога
                            │ ScoreBrain: кандидати × score (таблиця евристик нижче), шум, max
                            │ AIController: не-wait → чекає reactionDelay → виконує
                            ▼
                      CardPlayService.TryPlay(side, handIndex, point)   ← ті самі перевірки, що й у гравця
```
Мозок не торкається сцени: лише читає `AIContext` і повертає `AIAction`. Тому його можна тестувати на знімку, зібраному вручну (`RandomBrainTests`), і крутити в headless-симуляції (E6-T1).

## Оцінки ситуації для ШІ (E3-T2, псевдокод)
Усі функції чисті: читають лише `AIContext`, коефіцієнти — параметри (їх передає `AIProfile`).
```
LaneThreat(lane, R):                       // загроза дорозі; R = radius (профіль, типово 8)
    defence = жива башта дороги ? її позиція : позиція своєї фортеці
    sum = 0
    для кожного ворожого юніта u, якщо dist(u, defence) ≤ R:
        sum += u.cost × u.hpFraction × (1 + (R − dist) / R)   // дорожчий, здоровіший і ближчий — страшніший (×1..×2)
    повернути sum

NeedsAntiAir(lane, R):  є ворожий Air-юніт у R від defence → true (Воїн/Голем проти нього марні)

WeakerEnemyLane():      дорога, де HP ворожої башти менше (знищена = 0 → найслабша; рівні → Left)
EnemyTowerHpFraction(lane) = HP / maxHP ворожої башти (0 — знищена)

BestCluster(units, r):  для кожного юніта як центру порахувати сусідів у r і їхню сумарну ціну;
                        найкращий — найбільша ціна, за рівності — більше юнітів; порожній список → false
```

## Евристики ScoreBrain (E3-T3): формула → навіщо → параметр профілю
Кандидати: `Wait` + для кожної карти з `cost ≤ energy`: Troop → оборона (L, R) і атака (L, R); Fireball → найкращий кластер ворогів; Heal → кластер своїх поранених (≤ 60 % HP). Кожен score × (1 + rng(−noise; +noise)); перемагає найбільший.

| Кандидат | Формула score | Навіщо | Параметри `AIProfile` |
|---|---|---|---|
| Оборона дороги | `defenseWeight × LaneThreat(lane, threatRadius) × counterFit − cost × 0,1`; `counterFit` = 1, якщо маска карти б'є тип загрози (Air при Дронах; Ground для юнітів), інакше 0,2 | «захищається, якщо вороги наблизилися до башти»; Воїн проти Дрона ≈ марний | `defenseWeight`, `threatRadius` |
| Атака дороги | `attackWeakLaneWeight × (0,5 + 0,5 × (1 − HP ворожої башти / max)) × (загроз нема ? 1 : 0,3) × SiegeFactor − cost × 0,1`; `SiegeFactor` = `1 + siegeBonus`, якщо маска карти — лише Building (Голем), інакше 1; пропускається, якщо `energy − cost < minEnergyReserve` | «атакує слабшу башту»; база 0,5 — відхилення від тікета (з `1 − hp` ШІ ніколи не нападав би першим); без `SiegeFactor` Голем із найбільшим штрафом за ціну не грався ніколи (E6-B1) | `attackWeakLaneWeight`, `siegeBonus`, `minEnergyReserve` |
| Вогняна куля | `spellClusterWeight × Σ ціна юнітів у кластері − cost × 0,1`, лише якщо `count ≥ minClusterCountForSpell` | «заклинання проти груп військ» | `spellClusterWeight`, `minClusterCountForSpell` |
| Лікування | `spellClusterWeight × Σ ціна поранених у радіусі × 0,5 − cost × 0,1`, лише якщо поранених у радіусі ≥ `max(1, minHealCount)` | підтримка своїх; один приречений юніт — не привід (E6-B1: було 12–14 лікувань за матч, стало ~2) | `spellClusterWeight`, `minHealCount` |
| Wait | `saveForBigCardWeight`, якщо в руці є карта з `cost ≥ bigCardCost`, `cost + minEnergyReserve > energy` і `max(загроза) < 1`; інакше 0 | «накопичує енергію для сильних карт»; резерв враховано з E6-B1 — інакше при 5 енергії Save вимикався, атака Голема ще блокувалась резервом і ШІ грав дешевшу карту | `saveForBigCardWeight`, `bigCardCost`, `minEnergyReserve` |

Точки: оборона — середина між точкою захисту (башта або фортеця) і найближчою загрозою, затиснута в зону дороги; атака — вісь дороги за 1,5 тайла від річки на своєму боці. Затримка `reactionDelay` і шум `randomNoise` роблять ШІ «людянішим» і різним за рівнями.

## Складність = дані (E3-T4)
Рівень складності — це лише інший `AIProfile.asset`; коду під рівень немає. Меню показує кнопки з `displayName` профілів у порядку `ArenaInstaller._aiProfiles` (Easy, Normal, Hard).
```
Сцена завантажена → ArenaInstaller.Start → GameManager у Ready (BattleLoop не крокує)
   MatchSettings.SelectedProfile == null  → StartPanel: [Легко] [Нормально] [Складно]  [Грати]
   «Грати» → StartMatchWith(profile): MatchSettings.Select(profile) → мозок = profile.useScoreBrain ? ScoreBrain : RandomBrain
             → AIController.Init(profile) → GameManager.StartMatch (Playing)
   EndScreen: [Restart] → LoadScene (SelectedProfile лишається → одразу StartMatchWith)   [Меню] → MatchSettings.Clear + LoadScene → StartPanel
```
| Рівень | Мозок | thinkInterval | reactionDelay | randomNoise | ваги евристик | siegeBonus | minHealCount | minEnergyReserve |
|---|---|---|---|---|---|---|---|---|
| Легко | RandomBrain (базовий ШІ GDD) | 2,0 | 1,5 | 0,6 | — | — | — | — |
| Нормально | ScoreBrain | 1,0 | 0,7 | 0,25 | 1,0 | 1,0 | 2 | 1 |
| Складно | ScoreBrain | 0,5 | 0,2 | 0,05 | 1,3 | 1,3 | 2 | 0 |

## Симуляція (E6-T1): матч без Play Mode

`BattleSimulator.Run(SimConfig)` прокручує цілий матч ШІ проти ШІ в EditMode (у тесті або `script run`) за ~40–90 мс (4800 кроків по 0,05 с). Це можливо лише тому, що з E1 логіка не живе в `Awake/Start/Update`:

| Чому працює | Де це закладено |
|---|---|
| Усі ігрові компоненти ініціалізуються явно через `Init(...)`, а кадр — через `Tick(dt)` з `BattleLoop.Step(dt)`; `Step` публічний і не дивиться на `Time` | §Р3, `BattleLoop`, `ITickable` |
| Час — лише `dt`, що передали; `Time.timeScale`/`Time.deltaTime` не використовуються всередині логіки | `GameManager.Tick`, `EnergyBank.Tick`, `Unit.Tick`, `AIController.Tick` |
| Випадковість — `System.Random(seed)` (тасування колоди, рішення ШІ); однаковий `SimConfig.seed` → побайтово однаковий `CsvRow` (`Deterministic_SameSeedSameResult`) | `Deck`, `ScoreBrain`/`RandomBrain` |
| Вигляд, звук, VFX, UI — лише підписники `GameEvents`; у симуляції їх просто не створюють, логіка цього не помічає | «Подія → ефект/звук», `UnitFactory.SetHeadless` |
| Сцена не потрібна: дороги, башти й `Systems` збираються кодом так само, як у `TestArena`; `Unit.OnDied`/`Projectile.Finish` викликають `Destroy` лише в Play — у EditMode мертві об'єкти чекають `DestroyImmediate(root)` у `finally` | `BattleSimulator.RunInternal/Cleanup` |
| Пошук цілей — `UnitRegistry` + чиста `TargetSelector.FindBest`, без Physics2D, тож фізичний крок не потрібен | §Правило вибору цілі |

Що НЕ симулюється: ввід гравця (обидві сторони — `AIController`), анімації/VFX/звук, `Destroy`-затримки. `AIProfile.seed` у симуляції ігнорується — інакше два ШІ з одним профілем отримали б один RNG і грали б дзеркально; мозок сторони A сідає на `seed + 2`, сторони B — на `seed + 3` (як `ArenaInstaller`: `_seed + 2`).

Запуск: `unity command test run --mode editor --filter ArcaneTowers.Tests.SimulationTests` (2 швидкі тести) і окремо `--filter ArcaneTowers.Tests.SimulationTests.Run100Matches --include-explicit true` → `Logs/sim_<дата>.csv` (папка `Logs/` у `.gitignore`, тому CSV — артефакт прогону, його підсумок переносить звіт E6-T2). Швидка діагностика без тестів: `script run --file AgentScripts/SimProbe.cs --entry ArcaneTowers.AgentScripts.SimProbe.Run` (5 пар профілів, seed 11) або `.EasyMirror`.

Перший прогін 100 матчів Normal vs Normal (seed 1…100, 2026-11-08): PlayerWin 45 / EnemyWin 48 / Draw 7, усі 240 с, **0 знищених башт у 100 матчах**, ~48 карт і ~45 юнітів на сторону, HP споруд у кінці ≈ 5790/6000, «згоріла» енергія 0 — результат вирішує лише тай-брейк по HP. Це вхід для E6-T2 (баланс тут не чіпали).

## Умови завершення матчу (§1, `MatchRules.Evaluate`)
Перевіряються згори вниз, перша виконана дає результат. `GameManager.Tick` викликає щокадру; `timeUp` = `Elapsed ≥ matchDuration` (240 с).

| № | Умова | Результат |
|---|---|---|
| 1 | обидві фортеці мертві (в одному тіку) | Draw |
| 2 | фортеця гравця мертва | EnemyWin |
| 3 | фортеця ворога мертва | PlayerWin |
| 4 | час не вийшов | None (матч триває) |
| 5 | знищених ворожих башт більше у гравця / у ворога | PlayerWin / EnemyWin |
| 6 | сумарне HP споруд (фортеця + 2 башти, мертві = 0) більше у гравця / у ворога (`Mathf.Approximately` → рівні) | PlayerWin / EnemyWin |
| 7 | інакше | Draw |

Після `Ended` `BattleLoop.Update` не крокує (юніти й башти завмирають), `GameManager.Tick` нічого не змінює.

## Війська (§Р6) і маски цілей (§Р5)
Поведінку задають лише дані `UnitData` (`kind`, `targets`, `isRanged`); жодного `if (name == "Golem")` у коді. Перевіряють `UnitDataValidationTests` і `TargetRulesScenarioTests`.

| Карта | kind | Ціна | HP | Шкода | Інтервал | Дальн. | Огляд | Швидк. | bodyRadius | targets | spawnCount / spread | Снаряд |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Воїн | Ground | 3 | 900 | 100 | 1,2 | 0,8 | 5,5 | 1,0 | 0,35 | Ground, Building | 1 | — |
| Лучник | Ground | 3 | 260 | 55 | 1,0 | 5,0 | 5,5 | 1,0 | 0,30 | всі | 2 / 0,6 | 12 т/с |
| Голем | Ground | 5 | 3000 | 160 | 1,5 | 0,9 | 7,0 | 0,6 | 0,70 | лише Building | 1 | — |
| Дрон | Air | 4 | 380 | 75 | 1,0 | 2,0 | 5,5 | 1,5 | 0,35 | всі | 1 | 9 т/с |

Наслідки масок: Воїн і Голем не бачать Дрона (Air); Голем проходить повз юнітів до башти; Дрона б'ють лише Лучник, Дрон і башти (`Ground | Air`). Розкид по колу: `SpreadOffset(i, n, r)` = `r · (cos 2πi/n, sin 2πi/n)`, для одного юніта 0.

## Правило вибору цілі
Джерело: `docs/GDD.md` §Р5. Реалізація: `TargetSelector.FindBest` (`Scripts/Core/TargetSelector.cs`). Тести: `Tests/EditMode/TargetSelectorTests.cs` (11) — по одному на кожен крок правила.

1. Кандидати — список `ITargetable` (у грі — `UnitRegistry.All`; у тестах — `FakeTarget`). Відкидаються: своя команда, мертві (`IsAlive == false`), ціль, чий `Kind` не входить у `TargetMask` атакувальника (`TargetMaskUtil.Allows`).
2. Відстань до цілі = `Vector2.Distance(from, target.Position) − target.Radius` (до краю тіла). Якщо більша за `sightRange` — ціль відкидається. Тому велика башта «видна» раніше, ніж її центр увійшов у радіус.
3. З решти береться найближча; за (майже, `Mathf.Approximately`) рівної відстані — з меншим `InstanceId`, щоб результат не залежав від порядку в списку.
4. Нікого — `null` (юніт іде своєю дорогою).

`IsInAttackRange`: відстань між краями тіл = `Distance − selfRadius − target.Radius`; у дистанції, якщо вона `≤ attackRange` (`attackRange` в SO задано саме «від краю до краю»).
Утримання поточної цілі (`sightRange × 1,2`) і перевибір раз на 0,25 с — не тут, а в `UnitCombat` (E1-T4).

## Editor-інструменти (меню Tools → Arcane Towers)
| Пункт меню | Клас | Що робить |
|---|---|---|
| Tools → Arcane Towers → Create Default Data | `DefaultDataCreator.CreateAll()` | створює/оновлює `Data/Units/{Warrior,Archer,Golem,Drone}.asset`, `Data/Spells/{Fireball,Heal}.asset`, `Data/Cards/{Warrior,Archer,Golem,Drone,Fireball,Heal}.asset`, `Data/Decks/{PlayerDeck,EnemyDeck}.asset`, `Data/AI/{Easy,Normal,Hard}.asset`, `Data/Towers/Tower.asset`, `Data/Towers/Fortress.asset`, `Data/ArenaConfig.asset`, `Data/MatchRules.asset` (ідемпотентно) |
| Tools → Arcane Towers → Build Arena | `ArenaBootstrapper.BuildArena()` | створює/перезаписує `Scenes/Arena.unity` з `ArenaConfig.asset` і `Tower.asset`/`Fortress.asset` (Y-сортування на Renderer2D, Tile-асети, тайлмап арени `Arena/{Water, Ground, Roads, Decor}`, `LanePath`, `Tower` на 6 спорудах, `BattleLoop` + `ArenaInstaller` + `GameManager` + `SpellCaster` + `UnitFactory` + `PlayerInputController` + `AIController` + `DebugSpawnPanel` на `Systems`, `EventSystem`, зони `DeployZones`, контейнер `Units`, смуги `HpBars`, Canvas `HUD` з `UIManager` через `HudBuilder`; TMP Essentials імпортуються автоматично, шрифт `Art/Fonts/HudFont SDF.asset` створює `TmpSetup`), додає Sorting Layers, ставить сцену першою в Build Settings. Повторний запуск — той самий вміст (fileID об'єктів Unity генерує випадково, тому байти різняться). Агент: `script run --file AgentScripts/BuildArena.cs --entry ArcaneTowers.AgentScripts.BuildArena.Run` |
| Tools → Arcane Towers → Asset Inventory | `AssetInventory.Run()` | перезаписує `docs/asset-inventory.md`: по таблиці на кожен пак у `Assets/ThirdParty/` (файл, ширина×висота, здогадка сітки). Запускати після додавання/видалення паків. Агент: `script eval 'ArcaneTowers.Editor.AssetInventory.Run();'` |
| Tools → Arcane Towers → Build Tiles | `TileAssetBuilder.BuildAll()` | 63 Tile-асети в `Art/Tiles/` з нарізаних спрайтів Tiny Swords (Build Arena викликає сам) |
| Tools → Arcane Towers → Create Slice Config | `SliceConfigCreator.CreateOrUpdate()` | створює/перезаписує `Data/Art/SliceConfig.asset` (10 аркушів). Агент: `script eval 'ArcaneTowers.Editor.SliceConfigCreator.CreateOrUpdate();'` |
| Tools → Arcane Towers → Apply Import Rules | `SpriteImportRules.Apply()` | налаштовує імпорт усіх текстур `Assets/ThirdParty/` (729 PNG; повторний запуск — 0 реімпортів). Запускати після Create Slice Config, бо Multiple береться зі списку |
| Tools → Arcane Towers → Slice All | `SpriteSheetSlicer.SliceAll()` | нарізає аркуші зі `SliceConfig`: 282 спрайти (Warrior 48, Archer 52, Dead 14, Explosion 9, Fire 7, Foam 8, Flat 34, Bridge 10); повторний запуск не змінює .meta (spriteID збережені) |
| Tools → Arcane Towers → Generate Animations | `UnitAnimationGenerator.GenerateAll()` | 8 × 4 кліпи + 8 контролерів + 8 префабів + посилання в `UnitData`. Перевірка: eval по `Art/Animators` → у кожного 4 стани, default Idle (Warrior: Idle 6, Run 6, Attack 6, Dead 7 кадрів; Archer: 6/6/8/7; Drone: 2/2/2/1) |
| Tools → Arcane Towers → Build Unit Prefabs | `UnitPrefabBuilder.BuildAll()` | лише префаби + посилання (контролери мають уже існувати) |
| Tools → Arcane Towers → Build VFX | `VfxBuilder.BuildAll()` | 9 префабів ефектів + `VfxLibrary.asset` (Build Arena викликає сам) |
| Tools → Arcane Towers → Build Card Icons | `CardIconBuilder.BuildAll()` | 6 іконок 128×128 у `Art/CardIcons/` + `CardData.icon` (Build Arena викликає сам) |
| Tools → Arcane Towers → Build Atlases | `AtlasBuilder.BuildAll()` | 7 атласів у `Art/Atlases/` (Build Arena викликає сам) |
| Tools → Arcane Towers → Apply Audio Import Rules | `AudioImportRules.Apply()` | налаштування імпорту 319 кліпів ThirdParty (Build Arena викликає сам) |
| Tools → Arcane Towers → Build Audio Mixer | `AudioMixerBuilder.BuildOrLoad()` | `Audio/GameMixer.mixer` (5 груп, MusicVol/SfxVol); якщо внутрішнє API Unity зміниться — виняток з інструкцією зробити вручну |
| Tools → Arcane Towers → Create Sound Library | `SoundLibraryCreator.CreateOrUpdate()` | `Data/Audio/SoundLibrary.asset`: 16 записів + 2 треки |
| Tools → Arcane Towers → Build Windows | `BuildScript.BuildWindows()` | Player Settings + Windows x64 білд `Build/Windows/ArcaneTowers.exe` (лише сцена Arena). E6-T4: 226,2 МБ, 99 с, 0 помилок, 0 попереджень |
| Tools → Arcane Towers → Apply Player Settings | `BuildScript.ApplyPlayerSettings()` | назва, 1920×1080 Windowed, Run In Background, іконка-замок `Art/Icon/AppIcon.png`; ідемпотентно (Build Windows викликає сам) |

## Editor-інструменти: імпорт/нарізка (E4-T2)
Порядок після появи нових PNG у `Assets/ThirdParty/`: Create Slice Config → Apply Import Rules → Slice All → Asset Inventory. Усе через `TextureImporter`/`.meta`; самі PNG не змінюються.
```
PNG на диску ──LoadImage──► пікселі ──сітка cellW×cellH, клітинка порожня? пропустити──► SpriteRect[] {name = prefix_row_col, rect, pivot, spriteID}
                                                                                           │
TextureImporter (Multiple) ◄── ISpriteEditorDataProvider.SetSpriteRects + ISpriteNameFileIdDataProvider ◄──┘ → Apply → SaveAndReimport
```
| Пак | filterMode | PPU | Чому |
|---|---|---|---|
| TinySwords_CC0 | Point | 64 | піксель-арт; тайл 64 px = 1 юніт, кадр юніта 192 px = 3 юніти (видима фігура ≈ 1 юніт) |
| FlappyBat_CC0 | Bilinear | 400 | растровий; 409 px заввишки ≈ 1 юніт |
| Kenney_UIPack, Kenney_ParticlePack | Bilinear | 100 | растрові; reference PPU Canvas = 100 → нативний розмір в uGUI |

Рядок 0 — верхній ряд аркуша (як бачимо PNG); `Rect` у Unity рахується знизу, тому `y = height − (row + 1) × cellH`. Pivot юнітів (0,5; 0,30) → для 192 px це 57,6 px від низу: виміряно по кадру (0,0) Warrior/Archer — найнижчі непрозорі пікселі на 56–58 px (ноги + намальована тінь); з (0,5; 0,15) із тікета фігура висіла на ~0,45 т над точкою логіки (E4-T3). Споруди (одиночні спрайти) — pivot (0,5; 0,1) через `TextureImporterSettings`.

## Як додати карту (без правки коду)
Нова карта = нові `.asset` + запис у колоді; C# не змінюється (CLAUDE.md, архітектурне правило). **Перевірено в E7-T5** картою «Списник» (`AgentScripts/AddSpearman.cs`, деталі й покрокова інструкція — `docs/defense/04-add-card.md`): карта зіграна, Списник атакував Дрона, змінено лише `.asset`/`.prefab`/`.png`.
1. **Юніт** (лише для карти військ). `Assets/_Game/Data/Units/` → виділити схожий асет (напр. `Warrior.asset`) → Ctrl+D → перейменувати.
   Або ПКМ → Create → Arcane Towers → Unit Data. У Inspector задати: `displayName`, `kind` (Ground / Air), `maxHp`, `damage`, `attackInterval`,
   `attackRange`, `sightRange`, `moveSpeed`, `bodyRadius`, `targets` (кого б'є: Ground / Air / Building), `isRanged` + `projectileSpeed`.
2. **Вигляд юніта.** `visualPrefabPlayer` / `visualPrefabEnemy` — узяти готовий префаб із `Prefabs/Units/` (вигляд іншого юніта). Колір і масштаб «запечені» в префаб
   (`UnitPrefabBuilder` застосовує `tintPlayer`/`visualScale` лише для 8 записів `UnitVisualSpec.All`), тому для іншого кольору — Ctrl+D на префабі й колір у його `Body` (E7-T5).
   Порожні префаби — юніт малюється кольоровим квадратом.
   Нові анімації з нового аркуша вже потребують запису в `UnitVisualSpec.All` (Editor-код) — це поза «без коду».
3. **Заклинання** (лише для карти-заклинання). `Assets/_Game/Data/Spells/` → Ctrl+D на `Fireball.asset` або `Heal.asset`;
   задати `effect` (Damage / Heal), `radius`, `delay`, `damage`, `buildingDamageMultiplier`, `heal`.
4. **Карта.** `Assets/_Game/Data/Cards/` → Ctrl+D на схожу карту (або Create → Arcane Towers → Card Data). Задати унікальний `cardId`,
   `displayName`, `cost`, `icon` (Tools → Arcane Towers → Build Card Icons згенерує з тіла префаба), `kind` (Troop / Spell); для Troop — `unit`, `spawnCount`, `spawnSpread`; для Spell — `spell`.
5. **Колода.** `Assets/_Game/Data/Decks/PlayerDeck.asset` (і/або `EnemyDeck.asset`, щоб нею грав ШІ) → у списку `cards` замінити одну карту на нову.
   У колоді рівно 6 карт (`Deck.DeckSize`; `DeckData.OnValidate` попереджає в консолі, якщо ні).
6. **Перевірка.** Build Arena → Play → карта в руці або в черзі; зіграти її у своїй зоні. ШІ оцінює карту за даними (`cost`, `kind`, `targets`, заклинання), окремого коду під неї нема.
   E7-T5: `UiSkinTests.AllCards_HaveIcons128` рахував рівно 6 асетів карт у `Data/Cards`; виправлено на `≥ 6` — нова карта даними тестів не ламає. Create Default Data перезаписує `PlayerDeck` стандартними картами.
   Тести: `unity command test run --mode editor --filter ArcaneTowers` — мають лишитися зеленими.
7. **Увага:** меню Tools → Arcane Towers → Create Default Data перезаписує колоди й 4 стандартні юніти/карти до типових значень,
   тобто нова карта зникне з колоди. Після ручного додавання це меню не запускати (або додати карту в колоду знову).

## Як змінити правило цілі
Правило §Р5 розкладено на дані і одну чисту функцію:
| Що змінити | Де | Код? |
|---|---|---|
| кого юніт/башта має право атакувати (наземних, повітряних, споруди) | `UnitData.targets` / `TowerData.targets` — `TargetMask` (прапорці Ground / Air / Building) в Inspector асета | ні |
| ким юніт є для інших (наземний чи літає — і чи йде через міст) | `UnitData.kind` (`TargetKind`) | ні |
| радіус виявлення / дистанція удару | `UnitData.sightRange` / `attackRange`; башта — `TowerData.attackRange` | ні |
| як вибирається ціль з дозволених (найближча до краю тіла, нічия → менший `InstanceId`) | `TargetSelector.FindBest` у `Scripts/Core/TargetSelector.cs` — напр. «найслабша» = порівнювати `Health.Fraction` замість відстані | так, 1 функція |
| як довго тримати ціль і як часто перевибирати | константи `UnitCombat.HoldRangeFactor` (1,2) і `RetargetInterval` (0,25 с) в `Scripts/Units/UnitCombat.cs`; башта перевибирає в `Tower.Tick`, коли ціль мертва або поза дистанцією | так, константа |
| кого б'є / лікує заклинання | виклики `SpellArea.CollectInRadius(...)` у `SpellCaster.ApplyDamage` / `ApplyHeal` (команда, `includeBuildings`) | так |
Маски: `Scripts/Core/TargetKind.cs` (`TargetKind`, `TargetMask`, `TargetMaskUtil.Allows`). Після зміни — тести `TargetSelectorTests`, `TargetMaskTests`, `UnitCombatTests`, `TowerTests`.

## Де шукати баг
Порядок: (1) консоль (`unity command console get`); (2) знайти в таблиці нижче клас, що відповідає за симптом; (3) якщо симптом — «не чути / не видно / не оновилось»,
перевірити ланцюжок «подія → підписник» з таблиці «Події»: чи кидається подія (лог у місці `Raise…`), чи підписаний слухач (його `Init()` викликано ПІСЛЯ
`GameEvents.ClearAll()` в `ArenaInstaller.Start`), чи не відписався він (`OnDestroy`); (4) відтворити EditMode-тестом на `TestArena` або `BattleSimulator`.
| Симптом | Де дивитись |
|---|---|
| юніт не атакує ціль / б'є не того | `UnitData.targets`, `TargetSelector.FindBest`, `UnitCombat.Evaluate` (утримання, перевибір) |
| юніт іде крізь річку / не туди | `UnitMovement.ViaBridge` (правило мостів), `GetLaneDestination`, `ArenaContext.GetLaneObjective` (башта → фортеця) |
| юніт стоїть і не рухається | `Unit.Tick` (стан), `BattleLoop` (чи зареєстрований), `GameManager.State` (`Update` крокує лише в Playing) |
| карта не грається / «не та зона» | `CardPlayService.TryPlay` → `PlayResult`, `DeployRules`, `ArenaConfig` (зони) |
| енергія росте неправильно | `EnergyBank.Tick`, `MatchRulesData` (`energyRateNormal/Fast`, `doubleRateAt`) |
| матч не закінчується / не той результат | `MatchRules.Evaluate` (таблиця умов), `GameManager.Snapshot` |
| ШІ не грає або грає дивно | `AIController.Tick` (`thinkInterval`, `reactionDelay`), `ScoreBrain` / `ScoreHeuristics`, `AIProfile`; увімкнути `ArenaConfig.showDebug` — лог рішень ШІ |
| немає звуку / ефекту / HUD не оновився | таблиця «Події» → слухач (`AudioManager` + `SoundLibrary`, `VfxManager` + `VfxLibrary`, `UIManager`) |
| після «Ще раз» щось подвоїлось | статика: `UnitRegistry.Clear()` і `GameEvents.ClearAll()` в `ArenaInstaller.Start` |

## Відомі спрощення
- Зіткнень між юнітами немає: рух лише через `transform.position`, без Rigidbody2D/коллайдерів; юніти однієї дороги можуть накладатися (рішення E1-T6).
- Юніти без `visualPrefab` — `UnitFactory` малює квадрат зі спрайта Square (E1-T6/E1-T7); префаби — пізніше.
- Снаряди без фізики й не промахуються: летять до поточної позиції цілі (E1-T7).
- Баланс §Р6 на «сірій» арені: самотній Воїн гине на y ≈ 7,3 у перехресті башти (з y = 0,9) і фортеці (з y = 6,7), не дійшовши до дистанції атаки (y = 7,6). Тюнінг — етап 6.

- `GameManager.StartMatch` не чистить статику (тікети E2-T3/E2-T7 пропонували): `UnitRegistry.Clear()` і `GameEvents.ClearAll()` стоять в `ArenaInstaller.Start` до `Init` башт і підписок HUD, бо інакше щойно зареєстровані башти й підписники випали б. Restart = `SceneManager.LoadScene` тієї ж сцени, тому `Start` виконується знову (рішення E2-T3, E2-T7).
- Музика (E5-T3): у меню звучить той самий бойовий трек тихіше (окремого треку меню немає) — при старті матчу лише підіймається гучність; перехід на «Five Armies» прив'язаний до порога подвійної енергії (180 с), а не до «останньої хвилини» буквально — так GDD і задумано; крос-фейд рахується в `LateUpdate` по unscaled time, тому пауза/×8 його не ламають; `Crossfade.Volumes` обрізає cos(π/2) ≈ −4e−8 до 0.
- Звук (E5-T2): звук кліку на «Ще раз»/«Меню» чути лише частково — сцена одразу перезавантажується; `AudioSource.isPlaying` перевіряється раз на кадр у `LateUpdate` (простіше за корутини на кожен звук); карти ворога теж «шелестять» (CardPlayed обох команд, панорама за точкою). Якщо на слух щось не те — заміна лише в `SoundLibraryCreator` (вибір кліпів) або `SoundLibrary.asset`.
- Аудіо (E5-T1): мікшер створюється reflection-ом на внутрішні типи редактора (публічного API немає) — якщо Unity змінить їх, `AudioMixerBuilder` кине виняток з інструкцією створити мікшер вручну; FreePD.com закрився, тому музика — incompetech (CC BY 4.0, атрибуція обов'язкова); вибір джинглів Victory/Defeat/Draw і звуку Heal зроблено за назвами файлів, прослухати в E5-T2. У `Assets/ThirdParty/Kenney_UIPack/Sounds/` лишились 6 UI-кліків Kenney UI Pack — у бібліотеці не використані (беремо UI Audio).
- Атласи й вичитка (E4-T9): атласів 7, а не 5 — Kenney (растр, Bilinear) і Tiny Swords (піксель, Point) не можна класти в один атлас з одним фільтром; `Shadows.png` потрапляє в Tiles (папка Terrain/Ground), хоч використовується тінню юнітів — дублювати в Units не можна (Unity попереджає про спрайт у двох атласах). Споруди перенесено на шар Units, щоб юніт за баштою ховався за нею (Y-сортування), шар Buildings лишився порожнім. Pixel Perfect Camera не ставимо (масштаб 0,53 < 1). Таймер в останню хвилину показує «×2» без слова «енергія» — не влазило на стрічку.
- HUD (E4-T8): шрифт гри — Comfortaa (OFL, з кирилицею), бо в жодному з 12 шрифтів Kenney кирилиці немає (перевірено по таблиці cmap; `Font.HasCharacter` в Unity показував true через системний fallback). Атлас статичний (2048, 72 pt) — асет не змінюється у грі; рідкісні символи — fallback LiberationSans SDF. Іконки карт робляться копіюванням пікселів, а не камерою + RenderTexture (той самий результат, без залежності від рендера). Таймер — угорі праворуч, бо по центру смуга HP ворожої фортеці. Зелений «+» для лікування — серце Kenney. Dev-панель IMGUI ліворуч угорі лишається до `showDebug = false`.
- Поділок на смузі енергії 10 — константа `HudBuilder.EnergySegments` (дорівнює `energyMax`); це лише візуал.
- Споруди (E4-T5): логічний слід башти 2×2 / фортеці 3×3 (bodyRadius 0,75 / 1,0) менший за спрайт (1,6×3,2 / 3,75×3 т) — юніти підходять до «підніжжя», а не до краю картинки; смуга HP стоїть над верхом спрайта і ховається після смерті; трясіння — лише View, логіка позиції не рухається. Смуга HP фортеці ворога перекривається таймером HUD — виправити в E4-T8.
- Тайлмап (E4-T4): міст 3 тайли завширшки зібрано з трьох вертикальних прольотів `Bridge_All` (у паку немає широкого мосту); піна `Foam.png` і камені `Rocks` не використані (анімовані 192 px блоки — за потреби в E4-T9); RuleTile не використано — краї обирає `TerrainEdges` (простіше пояснити). Споруди поки квадрати — E4-T5.
- Ефекти (E4-T7): зелених «+» у Kenney Particle Pack немає — лікування показують серця `symbol_01`; іскри — м'які кола `circle_05` (без окремого спрайта іскри); куля вогню падає вертикально з фіксованої висоти 6 т (не дуга); слід стріли зникає разом зі снарядом. Модулі ParticleSystem задані в коді (`VfxPresets`), а не в Inspector-і, щоб перегенерувати одним меню.
- Юніти (E4-T6): параметри вигляду (масштаб, tint, висота) перенесено в `UnitData` — префаби треба перегенерувати після зміни (Build Unit Prefabs); смуга HP юніта з'являється лише після першої шкоди й ховається після смерті; ефект появи — лише зсув Body. Усі 8 варіантів: `Screenshots/keep/E4-T6-lineup.png` (у git); сценарії `AgentScripts/UnitLineup.cs` (Lineup без старту матчу — юніти стоять; Battle 4×4 на правій дорозі). Вирішено лишити комплект A: Голем (Warrior ×1,7 + tint) і кажан читаються як окремі типи.
- Вигляд юнітів (E4-T3): Голем — ті самі кліпи, що Warrior (окремого голема в CC0-паку немає), відрізняється масштабом 1,7, tint-ом і швидкістю аніматора 0,5; Дрон — 2 кадри кажана на всі стани, атака = ривок. Кліп Dead (7 кадрів, 0,7 с) обрізається знищенням об'єкта через 0,5 с. `Animator.speed` не серіалізується у префаб, тому його ставить `UnitView.Bind`. Порядок малювання по Y (Transparency Sort Axis) ще не налаштований — юніти вище на дорозі можуть перекривати нижчих; масштаби/читабельність — E4-T6.
- Імпорт (E4-T2): тікет просив Point-фільтр і PPU 64 для всіх ThirdParty; застосовано лише до піксель-арту Tiny Swords, растрові паки (кажан, Kenney UI, частинки) — Bilinear, PPU 400/100, інакше вони виглядали б зубчасто й мали б неправильний розмір в uGUI. Таблиця правил — `SpriteImportRules.Rules`. Клас `SliceConfig` лежить в Editor-збірці, тому `_Game.Tests` посилається на `_Game.Editor`.
- Асети (E4-T1): Голем = Warrior ×1,7 + сірий tint (у CC0-паку голема немає); Дрон = растровий bevouliin-кажан в іншому стилі (зменшення + Bilinear); тайла «дорога» та іконок карт у паках немає — рішення в `docs/ASSETS.md` → «Прогалини й рішення». Розміри читаються з PNG-заголовка, а не з `Texture2D`, щоб не залежати від імпорту.
- Пасивний ворог (E2): потік карт гравця кожні 4 с зносить ліву башту за ~40 с ігрового часу; у `Stage2Match.ScriptedPush` після 500 HP башти карти не граються, щоб фортеця встояла і спрацював фініш по часу. Баланс — етап 6.

- Симулятор (E6-T1): `SimConfig` містить також `rules`/`arena`/`tower`/`fortress` (тікет перелічував лише колоди, профілі, seed, dt) — інакше довелося б шукати асети з runtime-збірки; `BattleSimulator` ігнорує `AIProfile.seed` (див. «Симуляція»); CSV пишеться в `Logs/`, яку ігнорує git; тест `SingleMatchCompletes` проходить за ~50 мс, тож dt лишили 0,05; `EnergyBank.Tick` більше не виходить рано при повній енергії — рахує `Wasted` (поведінка `Current` не змінилась: clamp той самий).
- Баланс (E6-T2/E6-B1): перший тюнінг (Лучник 4/50) робився на ШІ з багом — після E6-B1 перепровірено: з GDD-Лучником моно-колода все ще 78 %, тому лишили шкоду 50 при ціні 3 (38 %). Моно-колоди в `BalanceReport` — `DeckData` у пам'яті (6 посилань на одну `CardData`), не асети. `DefaultDataCreator` тримає ті самі цифри, що й `.asset` (інакше «Create Default Data» відкотив би тюнінг); GDD §Р6 лишається «стартовим», актуальні значення — у BALANCE.md. Дзеркало Normal усе ще 100 % за часом (башти падають у ~⅓ матчів, фортеця — ні): ШІ не вміє «дотискати», це поза E6.
- PlayMode-тест (E6-T3): `FindAnyObjectByType` лише в тесті (у runtime-логіці заборонено); кнопки меню й екрана результату тиснуться через `onClick.Invoke()`, а не через Input System; перед «Ще раз» ставиться `Time.timeScale = 0`, щоб перший кадр нової сцени не зрушив таймер із 240 (інакше HUD показав би 3:59); гравця ніхто не імітує — Easy без опору зносить фортецю за ~238 с. Через CLI PlayMode-тести лише асинхронно (`test run --mode playmode --async-tests true` → `test status`): вхід у Play перезавантажує домен і рве синхронний HTTP-запит.
- Білд (E6-T4): лише Windows x64. Тікет просив `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, але в Unity 6.6 `DEVELOPMENT_BUILD` застарів (попередження UAC0009), тому використано `UNITY_ENABLE_CHECKS` (визначений в Editor і в Development/Checked-білдах, відсутній у Release). Білд зібрано з відкритого Editor-а через `BuildScript.BuildWindows()` (`script eval`); шлях для CI при закритому Editor-і — `unity build … --execute-method`. Player Settings виставляє код (`ApplyPlayerSettings`), а не ручні правки `ProjectSettings.asset`, щоб їх можна було відтворити.
- Фортеця активна від початку матчу: стріляє з першої секунди, як і башти доріг (у Clash Royale «королівська» башта вмикається лише після удару по ній). `Tower.Tick` для фортеці не має окремої умови активації.
- Лікування не діє на будівлі: `SpellCaster.ApplyHeal` збирає лише свої юніти (`includeBuildings = false`), башти й фортеця HP не відновлюють.
- Рух — прямий до точки (`Vector2.MoveTowards`), без пошуку шляху (NavMesh заборонено): юніт іде по waypoint-ах своєї дороги, а до цілі — навпростець;
  єдина «перешкода» — річка: наземний юніт по інший бік річки спершу йде на міст своєї дороги (`UnitMovement.ViaBridge`), Air летить напряму.

## Журнал змін за етапами
| Етап | Тікети | Що з'явилося | Тег |
|---|---|---|---|
| E0 | E0-T1…E0-T5 | Unity 6000.6.8f1 (Universal 2D/URP), git, PlayerSettings; збірки `_Game`/`_Game.Editor`/`_Game.Tests`, `GameVersion` + `SanityTests`; Unity CLI 1.0.0-beta.17 + Pipeline, довідник команд у CLAUDE.md і `docs/cli-commands.txt`; цикл «скрипт → компіляція → помилка → тест → скріншот» перевірено (E0 завершено) | — |
| E1 | E1-T1…E1-T8 | «Сіра» битва: базові типи (`Team`, `TargetKind/Mask`, `ITargetable`), SO `UnitData`/`TowerData`/`ArenaConfig` + `DefaultDataCreator`; `Health` з подіями; `UnitRegistry` + чистий `TargetSelector` (§Р5); `ArenaBootstrapper` → `Arena.unity` (камера, земля/річка/дороги/мости, `LanePath`, 6 споруд, Sorting Layers); `BattleLoop`/`ITickable`, `GameEvents`, `Tower` з автоатакою, `ArenaInstaller`; `Unit` + `UnitMovement` (waypoint-и, міст) + `ArenaContext`; `UnitCombat`, `Projectile`, `UnitFactory`; `DebugSpawnPanel`, сценарії `Stage1Scenarios`. 73 EditMode-тести. Скріншоти E1-T8 (дуель на мосту, зруйнована башта, похід до фортеці) | — |
| E2 | E2-T1…E2-T8 | Економіка, карти, правила: `EnergyBank` + `MatchRulesData`; `CardData`/`SpellData`/`DeckData` + `Deck` (6/4/2); `MatchRules` + `GameManager` (таймер 240 с, Ready/Playing/Ended, `PlayerSide` ×2, гейт `BattleLoop`); 4 війська і 6 карт даними (`DefaultDataCreator`), `UnitFactory.SpawnCard`; `SpellArea` + `SpellCaster` (Вогняна куля, Лікування); `DeployRules`, `CardPlayService`, `PlayerInputController` (Input System), `DeployZoneHighlighter`, EventSystem; HUD на uGUI + TMP (`HudBuilder`, `UIManager`, view-класи, `StructureHpBar`, динамічний шрифт з кирилицею), Restart через перезавантаження сцени; інтеграційні сценарії `Stage2Match` (Victory по часу, Draw). 167 EditMode-тестів. Скріншоти E2-T4 (Дрон), E2-T6 (зони), E2-T7 (HUD, Draw), E2-T8 (Victory, Draw) | `v0.2-rules` |
| E3 | E3-T1…E3-T5 | Противник (MVP): `AIContext`/`UnitSnapshot` (знімок для ШІ), `IAIBrain` + `AIAction`, `RandomBrain` (базовий ШІ GDD), `AIController` (thinkInterval, reactionDelay, грає лише через `CardPlayService`); чисті оцінки `ThreatEvaluator`/`LaneAnalysis`/`ClusterFinder`; `ScoreBrain` + `ScoreHeuristics` (оборона, атака слабшої дороги, куля в кластер, лікування, накопичення, шум); рівні як дані `AIProfile` Easy/Normal/Hard, `MatchSettings`, стартове меню (`StartPanelView`) і кнопка «Меню»; `docs/MVP-CHECKLIST.md` (21 правило GDD → тест/скріншот). 196 EditMode-тестів. Критерій завершеності §16 виконано: меню → матч проти ШІ → результат → Restart/Меню без розробника | `v0.3-mvp` |
| E4 | E4-T1…E4-T9 | Графіка: паки Tiny Swords (CC0, Update 010), Flappy Bat, Kenney UI/Particle/Fonts, Comfortaa (OFL) у `ThirdParty/` з інвентарем; імпорт і нарізка кодом (`SpriteImportRules`, `SliceConfig`, `SpriteSheetSlicer`); анімації й префаби юнітів кодом (`UnitAnimationGenerator`, `UnitPrefabBuilder`, `UnitView`, `UnitHpBar`); тайлмап арени (`ArenaTilemapBuilder`, `TerrainEdges`, декор із seed) і Y-сортування; споруди зі спрайтами й руїнами (`TowerView`), смуги HP Kenney; параметри вигляду в `UnitData`; VFX на ParticleSystem (`VfxManager`, `VfxLibrary`, 9 префабів кодом); HUD/меню/екран результату в стилі гри (`UiSkin`, білдери, іконки карт, шрифт Comfortaa з кирилицею); Sprite Atlas V2 ×7. 218 EditMode-тестів. Скріншоти: `Screenshots/keep/E4-T6-lineup.png`, `E4-T9-before/after-*.png` | `v0.4-art` |
| E5 | E5-T1…E5-T3 | Звук: Kenney RPG Audio / Impact Sounds / UI Audio / Music Jingles (CC0) + Comfortaa-стиль HUD; музика Kevin MacLeod (CC BY 4.0, FreePD закрився); правила імпорту аудіо, `GameMixer.mixer` кодом (reflection), `SoundLibrary` (16 `SoundId`) і `MusicSet`; `AudioManager` на подіях з `VoiceLimiter` (16 голосів, ліміти на звук) і `SoundRouting`; `MusicPlayer` з рівноваговим крос-фейдом, подія `FinalMinuteStarted`, повзунки гучності в меню (`VolumeSettingsView`, PlayerPrefs). 227 EditMode-тестів | `v0.5-audio` |
| E6 | E6-T1…E6-T4, E6-B1 | Баланс і тестування: `BattleSimulator` + `SimConfig`/`SimResult` — headless-матч ШІ проти ШІ в EditMode (світ кодом, `Step(dt)` до кінця, ~50 мс/матч), `UnitFactory.SetHeadless`, `EnergyBank.Wasted`; `SimulationTests` (1 матч, детермінізм, Explicit ×100 → `Logs/sim_*.csv`); `BalanceReport` (Explicit, 9 серій × 50: дзеркало, 6 моно-колод, Hard↔Easy; шкода спорудам за джерелом) → `docs/BALANCE.md`: 30 варіантів ±10 %; баг ШІ E6-B1 (Голем ніколи не грався, спам Лікування) виправлено `SiegeFactor`/`minHealCount`/Save з резервом → у дзеркалі падають башти, Hard ламає фортецю Easy у ~50 %; після цього прийнято лише Лучник шкода 55 → 50 і куля спорудам ×0,25 (моно-Лучник 98 % → 38 %); E6-T3: `EdgeCaseTests` (8 граничних випадків: енергія 9,9 + 0,5 → 10, карта за всю енергію, дві фортеці в одному тіку → Draw, фортеця на 239,99 с → перемога, перевибір цілі після заклинання, Голем → фортеця, Restart чистить реєстр, Heal не воскрешає), збірка `_Game.PlayModeTests` з `FullMatchSmoke` (Arena → Easy → ×10 → EndScreen → Restart → 4:00; 24 с), таблиця «правило → тест» у `docs/MVP-CHECKLIST.md`; E6-T4: чиста консоль (повний матч Normal у Play + Restart: 0 помилок, 0 попереджень), `showDebug = false`, `DebugSpawnPanel.OnGUI` під `#if UNITY_EDITOR || UNITY_ENABLE_CHECKS`, pragma 0618 у `TmpSetup`, `BuildScript` (Player Settings: 1920×1080 Windowed, Run In Background, іконка-замок `Art/Icon/AppIcon.png`; Windows x64 білд лише з Arena), білд 226,2 МБ. 241 EditMode-тест + 1 PlayMode | `v0.6-release-candidate` |
| E7 | E7-T1…E7-T7 (виконано) | Підготовка до захисту: Mermaid-діаграми (класи ядра, «гравець грає карту», стани юніта, кадр `BattleLoop`), розділи «Як додати карту», «Як змінити правило цілі», «Де шукати баг», таблиця «Події» з фактичними слухачами, 4 спрощення з тікета; скрипт `docs/tools/check_architecture.py` (кожен `.cs` і тип у таблиці «Класи») — 0 пропусків; E7-T2…E7-T4 — репетиції `docs/defense/01…03` (пояснення класів, «що якщо», рядки коду звірені скриптом, квізи; 4 реальні рішення ScoreBrain через `AgentScripts/AIDecisionProbe.cs`); E7-T5 — нова карта «Списник» лише даними (`AgentScripts/AddSpearman.cs`, атакував Дрона, без `.cs`; знахідка — `UiSkinTests` рахував рівно 6 карт; за рішенням користувача Списника лишено в колоді гравця, тест — `≥ 6`, `v1.1`); E7-T6 — вправи `05-exercises.md` (розв'язок LowestHp перевірено: 247/247), гілка `defense/bug-hunt` (3 помилки, 5 червоних тестів, не мержиться) і розв'язки; E7-T7 — `docs/GRADING-EVIDENCE.md` (9 критеріїв, власні покращення), фінальні кадри `Screenshots/keep/E7-T7-*.png`, 246 EditMode + 1 PlayMode, консоль 0/0 | `v1.0` |
| E8 | E8-T1…E8-T6 (виконано перед E7-T2) | Полір графіки: арт-біблія `docs/ART-BIBLE.md` (стиль, палітра з пікселів спрайтів, правила, оцінка «до» 13/30 за 6 осями scorecard), `GamePalette`; агент-скрипти `PaletteSampler`, `VisualAudit` (Default-Material, сірі частинки, Image поза палітрою, дефолтний TMP, не-Point піксель-арт, текст за рамкою/на 9-slice бордюрі), `CaptureScenario` (однакові кадри «до/після»); E8-T2 — світ навколо арени (`WorldCoast`, `WorldDecorBuilder`, `SpriteLoop`: море на весь кадр до 21:9, бічні материки з селами, копальнею, вівцями, лісом, піна по всіх берегах, камені у воді), mipmap для світового піксель-арту (зникла «рябизна» трави), атлас `Tiles` → `World`; E8-T3 — HUD для 16:9: бокові панелі (`BattleHudView`, `ScoreView`), рука 2×2, рахунок башт, рівень ШІ, заголовковий шрифт Russo One (OFL) з обведенням, тонкі 9-slice Tiny Swords, картки з «скільки бракує», підйомом і наведенням, смуги HP кольорів палітри; HUD бою схований у меню; `HudOverlapCheck` — 0 перетинів з ареною на 1920×1080, 1280×720, 1366×768, 2560×1080; `VisualAudit` — 0 обрізаних текстів; E8-T4 — «відчуття бою»: `FeelSettings` (усі числа відгуків), `SpriteFeedback` (спалах, поява, згасання), `DamageNumbers` (пул, споруди + заклинання), `CameraShake`, `DeployPreview` (привид / коло / хрестик), світлі пульсуючі зони з контуром, тіні під спорудами й кільця команд під юнітами, тремтіння картки при відмові, ефекти в кольорах палітри й помітніший вибух фаєрбола; E8-T5 — меню з логотипом на стрічці між замками й підписами рівнів (`AIProfile.tagline`), банери «Бій!» і «Остання хвилина», екран результату як «момент» (затемнення, перехлест, набігання рахунку, конфеті, кнопки пізніше), переходи `ScreenFader` 0,3 с; `FullMatchSmoke` чекає переходів; E8-T6 — оцінка «після» 24/30 (було 13/30, кожна вісь ≥ 4), прохід виправлень (юніти ×1,2, іконка «Лікування»), білд 265,8 МБ / 34 с / 0 / 0, кадри «до/після» в `Screenshots/keep/` | `v0.7-graphics` |
| E8 (друге коло) | E8-T7 (за UI/UX-рецензією `docs/reviews/E8-ui-review.md`, 7/10) | Картки й відгук бою: ціна над рамкою вибору, рамка із заокругленими кутами (`ShapeSprites.CardFrame`), сірі іконки недоступних карт (`iconDisabled`) і приглушена ціна, «Далі» по центру без назви; привид з контуром (силует `GUI/Text Shader`), червоний поза зоною; заклинання — заливка, чітке кільце, маркери цілей (той самий `SpellArea`); яскравіші зони; таймер останньої хвилини на червоній стрічці з пульсом; жовтий банер «Остання хвилина»; більші числа урону й смуги HP юнітів, кільця команд з краєм чорнилом; смуги HP споруд біля верхівки. `VisualAudit` 0, `HudOverlapCheck` 0 ×4, 244 EditMode + 1 PlayMode, консоль 0/0; кадри `Screenshots/E8-T7-*.png` | — |
| E8 (друге коло) | E8-T8 | Меню й екран результату: у меню затемнення 0,75 і сховані смуги HP споруд, рівні-перемикач, більша «Грати», рівні відступи; результат — причина під заголовком, колонки «Ви | ШІ», зірки перемоги, «Ще раз» головна червона, нічия синя, затемнення 0,75 / 0,85, конфеті 72. `ReasonFor` + тест (245 EditMode), `FullMatchSmoke` зелений, `VisualAudit` 0 у меню; кадри `Screenshots/E8-T8-*.png` | — |
| E8 (друге коло) | E8-T9 (частина 1) | Зауваження користувача: текст у стрічках по центру смуги (`UiFactory.RibbonText`), іконки по центру вільного місця картки на медальйоні, Голем світлий «пісковик». Піксельний Дрон (`PixelDroneBuilder`), піксельні краплі ціни/енергії й клуби диму, серце 3 тони, руїни ×1,4, приглушені материки (`MainlandGround`), щільніший декор арени без стовпів, більші плашки HP, зірки результату лише при перемозі (`ResultStars`), конфеті під панеллю, золоті повзунки. Три незалежні рецензії (`docs/reviews/E8-T9-review-{a,b,c}.md`): 6,5 / 7 / 6,5 — ціль «> 7» ще не досягнута. 246 EditMode + 1 PlayMode, `VisualAudit` 0, `HudOverlapCheck` 0 ×4, консоль 0/0 | — |
| E8 (друге коло) | E8-T9 (частина 2) | Кам'яний Голем (`StoneGolemBuilder`, варіант А), піксельне серце (`ShapeSprites.PixelHeart`), візуальний розсув юнітів (`UnitView.Spread`), пунктирні зони, один шрифт у меню, жовто-білі числа урону. Четверта незалежна рецензія (`docs/reviews/E8-T9-review-d.md`) — 6,5; оцінки 4 рецензентів 6,5 / 7 / 6,5 / 6,5 стабілізувались (поради почали суперечити одна одній). Білд 270,4 МБ / 34 с / 0 / 0; 246 EditMode + 1 PlayMode, `VisualAudit` 0, консоль 0/0 | після exe: `v0.8-ui-polish` |
