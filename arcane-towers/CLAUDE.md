# CLAUDE.md — Arcane Towers (правила для агента)

## Проєкт
Навчальна 2D top-down тактична гра (Clash Royale-like): гравець проти ШІ. Студент мусить пояснити КОЖЕН рядок коду на захисті —
тому простота коду важливіша за «правильну» архітектуру.
- Повне завдання і прийняті рішення (§Р1–§Р9): `docs/GDD.md`
- Архітектура (оновлюється після кожного тікета): `docs/ARCHITECTURE.md`
- Асети й ліцензії: `docs/ASSETS.md`
- Тікети: `docs/tickets/` (виконуються по одному, у порядку з `docs/tickets/README.md`)

## Стек (не змінювати)
- Unity 6 LTS (6000.x), URP 2D Renderer, спрайти. Input System package (новий). uGUI + TextMeshPro.
- Unity Test Framework (NUnit), EditMode-тести для чистої логіки.
- Заборонено: NavMesh, Zenject/VContainer, UniTask, DOTS/ECS, Addressables, UI Toolkit для гри, `UnityEngine.Input` (старий ввід),
  `OnMouseDown`/`OnMouse*`, Physics2D для пошуку цілей, `FindObjectOfType`/`FindObjectsByType` у runtime-логіці, `UnityEngine.Random` у логіці
  (лише `System.Random` з seed), async/await, LINQ у методах `Tick` (у Editor/тестах — можна), синглтони (крім статичних `UnitRegistry`, `GameEvents`).

## Структура
```
Assets/_Game/Scripts/{Core,Units,Buildings,Cards,Match,AI,UI,Audio,Vfx}  → asmdef _Game (namespace ArcaneTowers.*)
Assets/_Game/Scripts/Editor                                               → asmdef _Game.Editor (лише Editor)
Assets/_Game/Tests/EditMode                                                → asmdef _Game.Tests
Assets/_Game/Data/{Units,Cards,Spells,Towers,Decks,AI,Audio,Vfx}        → ScriptableObject-и (.asset)
Assets/_Game/{Prefabs,Art,Audio,Scenes}                                   → префаби, власна графіка/звук, сцени (Scenes/SampleScene.unity — шаблонна)
Assets/Settings/                — URP 2D (Renderer2D, UniversalRP, Global Settings), InputSystem_Actions. Із шаблону; не чіпати без тікета.
Assets/ThirdParty/<PackName>/   — сторонні паки. НІКОЛИ не змінювати файли в ThirdParty/ (лише налаштування імпорту через скрипти).
AgentScripts/                   — (корінь репо, поза Assets) одноразові скрипти для `script run`.
Screenshots/                    — скріншоти перевірок (у .gitignore, крім Screenshots/keep/).
docs/                           — GDD, ARCHITECTURE, ASSETS, tickets, defense.
Порожні папки тримає .gitkeep (Unity ігнорує файли з крапки, .meta для них не створює).
```

## Архітектурні правила
- Ігрові компоненти НЕ мають Update/Awake/Start-логіки. Ініціалізація: `public void Init(...)`. Кадр: `public void Tick(float dt)`, викликається з `BattleLoop`.
  Дозволені винятки (перелічені в тікетах): `BattleLoop.Update`, `ArenaInstaller.Start`, `PlayerInputController.Update`, view-класи з `LateUpdate`, `DebugSpawnPanel.OnGUI`.
- Час у логіці — лише через `dt` (не `Time.time`/`Time.deltaTime` всередині `Tick`).
- Дані — ScriptableObject (`UnitData`, `CardData`, `SpellData`, `TowerData`, `DeckData`, `AIProfile`, `ArenaConfig`, `MatchRulesData`, `SoundLibrary`, `VfxLibrary`). Жодних «магічних чисел» балансу в коді.
- Нова карта має додаватися БЕЗ правки C#: новий `.asset` + додати в `DeckData`.
- Логіка не знає про звук/VFX/UI: вона кидає події (C# `event`, `GameEvents`), а представлення підписується.
- Сцена `Arena.unity` генерується меню Tools → Arcane Towers → Build Arena (`ArenaBootstrapper.BuildArena()`). Ручні правки сцени заборонені — змінюй бутстрапер.
- Пошук цілей: статичний реєстр `UnitRegistry` + чиста функція `TargetSelector.FindBest(...)`. Без коллайдерів.

## Стиль коду
- C# 9, 4 пробіли, PascalCase для типів/методів/властивостей, `_camelCase` для приватних полів, `[SerializeField] private` замість public полів.
  Виняток: поля даних у ScriptableObject-ах (`UnitData`, `TowerData`, `ArenaConfig` тощо) — public, бо це контейнери даних, які заповнює `DefaultDataCreator` (рішення E1-T1).
- Один клас — один файл, ≤ ~200 рядків; метод ≤ ~40 рядків.
- КОЖЕН клас починається з коментаря-шапки українською:
  ```
  // ============================================================
  // Клас: <Name>
  // Відповідальність: <1–2 речення>
  // Хто викликає / від чого залежить: <...>
  // Ключові правила GDD: <якщо є, з цифрами>
  // ============================================================
  ```
- Публічні методи — `/// <summary>` українською. Складні рядки — короткий коментар «чому».

## Робочий цикл (обов'язковий для КОЖНОЇ правки)
1. Правка файлів.
2. Перекомпіляція: `unity command script recompile` → опитувати `unity command script recompile_status` до `completed`/`up_to_date`.
3. Консоль: прочитати помилки/попередження (команда з довідника нижче). Помилки → виправити → п.2.
   Якщо Editor не відповідає — перевір Safe Mode: `unity status` / `unity pipeline editors` (колонки safeMode, serverReachable); виправ помилки компіляції в файлах і попроси користувача перезапустити Editor.
4. Тести: `unity command test run --mode editor --filter <Namespace або клас>` (async: опитувати `test status`). Усе має бути зеленим.
5. Якщо змінювалась сцена/візуал: `unity command script run --file AgentScripts/<X>.cs --entry <Namespace.Class.Method>` (наприклад, перебудувати арену),
   далі play → зачекати → screenshot у `Screenshots/<тікет>.png` → stop. Подивитись скріншот (Read) і описати, що на ньому.
6. Оновити `docs/ARCHITECTURE.md` (і `docs/ASSETS.md` для асетів). `git commit` з повідомленням `[E<етап>-T<номер>] <що зроблено>`.
7. Наприкінці тікета — короткий звіт: що зроблено, що перевірено (команди + результат), що НЕ зроблено і чому.

## Довідник команд (заповнено в E0-T4 для Unity CLI 1.0.0-beta.17 + Pipeline 0.10.0-exp.1; звіряти з `unity command --query <слово>` — CLI у beta і змінюється)
- статус Editor-а: `unity status` (чекати готовності: `unity status --until-ready`); Pipeline у Editor-ах: `unity pipeline editors` (команди `unity pipeline list` нема)
- пошук команди: `unity command --query <слово>` / `unity commands --grep <слово>`
- не засинати без фокусу: `unity command editor set_auto_tick --enabled true`. У Play без фокусу кадри НЕ йдуть (`Time` стоїть на 0): одразу після `editor.playmode start` виконати `unity command script eval 'UnityEngine.Application.runInBackground = true;'` (діє до виходу з Play).
- перекомпіляція: `unity command script recompile` | `unity command script recompile_status` (status: idle/triggered/compiling/completed/up_to_date). Синхронна обгортка: `unity recompile` — сама чекає й друкує таблицю помилок (severity/file/line/message).
- консоль: `unity command console get` (повертає entries + counts error/warn/log; `--level`, `--tail`, `--since` — див. docs/cli-commands.txt) | очистити: `unity command console clear`
- тести (Editor відкритий): `unity command test run --mode editor --filter <F>` — синхронно, повертає Summary {Total,Passed,Failed} і Results | `unity command test status` (no_tests, якщо прогін завершено)
- тести (Editor закритий, CI): `unity test . --mode EditMode --filter <F>`
- PlayMode-тести (E6-T3): лише асинхронно — `unity command test run --mode playmode --async-tests true --filter <F>` → опитувати `unity command test status` до `completed` (вхід у Play рве синхронний HTTP-запит); перед цим `editor set_auto_tick --enabled true`.
- скрипт у редакторі: `unity command script run --file AgentScripts/X.cs --entry ArcaneTowers.AgentScripts.X.Run`
- eval: `unity command script eval '<C#>'`
- play/stop: `unity command editor.playmode start` | `unity command editor.playmode stop` (пауза: `editor.playmode pause`). Синхронні: повертають «Entered/Exited play mode».
- скріншот: `unity command capture game_view --output-path Screenshots/<тікет>.png` (1280×720 за замовчуванням, `--width/--height`; Scene View: `capture scene_view`; `capture screenshot --view game` — застарілий)
- білд (Editor закритий): `unity build . --target StandaloneWindows64 --output-path Build/Windows/ArcaneTowers.exe`
- На кожен `unity command` додавати `--caller plugin --skill <назва скіла>` (інертні прапорці-мітки, як вимагає скіл unity-cli) і `--project-path .`.
- Глобальні прапорці (`--no-banner`, `--no-pager`, `--format json`) ставити ПІСЛЯ `--project-path`, не між `command` і назвою групи — інакше CLI вважає їх частиною імені команди.
- CLI лежить у `%LOCALAPPDATA%\Unity\bin`; якщо shell агента (Git Bash) його не бачить — додати цю папку в PATH на час сесії.
- Повний каталог команд з аргументами: `docs/cli-commands.txt` (перегенерувати після оновлення CLI/Pipeline).

## Межі
- Роби РІВНО те, що в тікеті. Розділ «Не робити» з тікета — обов'язковий.
- Не встановлюй нові пакети без вказівки в тікеті. Не чіпай ProjectSettings, якщо тікет цього не вимагає.
- Документацію Unity 6 перевіряй через Context7 MCP, а не з пам'яті: мануал — `/websites/unity_en-us_engine_6000_6`, Scripting API — `/websites/unity3d_scriptreference`.
- Якщо щось у тікеті суперечить цьому файлу або `docs/GDD.md` — зупинись і спитай користувача.
- Не комітити асети з ліцензією, що забороняє редистрибуцію (див. `docs/ASSETS.md`).
