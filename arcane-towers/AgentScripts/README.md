# AgentScripts

Одноразові C#-скрипти, які агент запускає в редакторі через Unity CLI:

    unity command script run --file AgentScripts/BuildArena.cs --entry ArcaneTowers.AgentScripts.BuildArena.Run

Папка поза `Assets/`, тому її зміни не викликають імпорт і domain reload. Усі класи — `public static`, entry point — `public static void Run()` (або інша назва, вказана в тікеті). Namespace: `ArcaneTowers.AgentScripts`.

Скрипти:
- `BuildArena.cs` — перебудувати сцену `Arena.unity` (`ArenaBootstrapper.BuildArena`).
- `SmokeScene.cs`, `SpawnTest.cs`, `Stage1Scenarios.cs`, `Stage2Match.cs`, `Stage4Visuals.cs`, `UnitLineup.cs` — сценарії перевірок етапів 1–4 у Play.
- `SimProbe.cs` (E6-T1) — без Play: `.Run` — по матчу для пар профілів Normal/Normal, Easy/Normal, Normal/Hard, Hard/Hard, Easy/Easy (seed 11) з підсумком і розкладом карт; `.EasyMirror` — Easy vs Easy для seed 1…6.
- `PaletteSampler.cs` (E8-T1) — без Play: домінантні кольори ключових спрайтів Tiny Swords → hex для `docs/ART-BIBLE.md`.
- `VisualAudit.cs` (E8-T1) — у Edit або Play: звіт порушень арт-біблії (Default-Material, сірі частинки, Image поза `GamePalette`, дефолтний шрифт TMP, піксель-арт не Point, текст за рамкою або на 9-slice бордюрі батька). Повніший у Play (тексти карт заповнені).
- `CaptureScenario.cs` (E8-T1) — у Play: `.Start` (Нормально + Грати, ×3, 6 юнітів гравця), `.Busy` (фаєрбол по лівій ворожій башті + руйнування правої), `.End` (руйнування ворожої фортеці → ПЕРЕМОГА); між викликами — `capture game_view`.
- `FontPreview.cs` (E8-T3) — у Play: порівняльний кадр шрифтів (Comfortaa, Russo One, Pixelify Sans) на пергаменті й стрічці + друк відсутніх гліфів; `.Show` / `.Hide`. Pixelify Sans після вибору з репозиторію прибрано — для колонки з ним треба повернути TTF.
- `HudOverlapCheck.cs` (E8-T3) — у Play: `.SetResolution1080/720/1366/Ultrawide` (Game view), кадр пізніше `.Run` — перетини видимих Graphic під `HUD/BattleHud` з прямокутником арени в пікселях (ціль 0).
