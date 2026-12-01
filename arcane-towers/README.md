# Arcane Towers

Навчальний проєкт Unity: однокористувацька тактична гра в реальному часі (Clash Royale-like) проти комп'ютерного противника.

**Статус: `v1.0` (2026-11-28)** — гра завершена за GDD §16: меню → повний матч проти ШІ (3 рівні) → результат → новий матч без розробника.
246 EditMode + 1 PlayMode тестів зелені, консоль 0 / 0, Windows-білд перевірено вручну. Докази за кожним критерієм оцінювання — `docs/GRADING-EVIDENCE.md`;
підготовка до захисту — `docs/defense/README.md`.

![меню](Screenshots/keep/E7-T7-start-menu.png)
![бій](Screenshots/keep/E7-T7-battle-all-units.png)

- Unity: **6 LTS (6000.x)** — точну версію вписати після E0-T1: `6000.6.8f1`
- Шаблон: Universal 2D (URP 2D Renderer)
- Ввід: Input System (новий). UI: uGUI + TextMeshPro.

## Документи
- `docs/GRADING-EVIDENCE.md` — 9 критеріїв оцінювання (100 балів): що зроблено, де доказ, ризики; власні покращення (E7-T7, `v1.0`).
- `docs/defense/` — репетиції захисту: пояснення класів, квізи, рішення ШІ, нова карта без коду, вправи, розв'язки гілки `defense/bug-hunt`.
- `docs/BALANCE.md` — звіт балансу (headless-симуляція), `docs/ART-BIBLE.md` — стиль і оцінка графіки, `docs/reviews/` — UI/UX-рецензії.
- `docs/MVP-CHECKLIST.md` — чекліст правил GDD → де в коді → як перевірено (E3-T5, `v0.3-mvp`).
| Файл | Для чого |
|---|---|
| `CLAUDE.md` | правила для агента (стек, структура, заборони, робочий цикл, довідник команд) |
| `docs/GDD.md` | завдання викладача + прийняті рішення §Р1–§Р9 (баланс, координати, асети, патерни) |
| `docs/ARCHITECTURE.md` | класи і зв'язки — оновлюється після кожного тікета, шпаргалка до захисту |
| `docs/ASSETS.md` | джерела й ліцензії всіх сторонніх асетів |
| `docs/asset-inventory.md` | згенерований перелік PNG у `Assets/ThirdParty/` з розмірами (Tools → Arcane Towers → Asset Inventory) |
| `docs/tickets/` | 55 тікетів у 9 етапах (усі виконано); порядок — у `docs/tickets/README.md` |

## Як працювати з агентом
1. Відкрити проєкт в Unity Editor (після E0-T1), у терміналі в корені репо запустити `claude`.
2. Дати агенту один тікет: «Виконай тікет docs/tickets/E1-T3.md». Не більше одного за раз.
3. Прочитати звіт агента, подивитись скріншоти в `Screenshots/`, за потреби — зіграти.
4. Коміт → наступний тікет.

## Як підняти середовище
1. Unity Hub + Unity **6000.6.8f1** (модуль Windows Build Support). У Hub: Add → Add project from disk → корінь репо.
2. Unity CLI (beta): у PowerShell `irm https://unity.com/install.ps1 | iex`, далі нова консоль і `unity --version` (перевірено з 1.0.0-beta.17; ставиться в `%LOCALAPPDATA%\Unity\bin`).
3. Пакет Pipeline (`com.unity.pipeline`) уже в `Packages/manifest.json`. Якщо зник — `unity pipeline install` у корені репо.
4. Плагін Unity для Claude Code: `claude plugin marketplace add Unity-Technologies/unity-agent-plugin`, потім `claude plugin install unity@unity-agent-plugin` (або ті самі `/plugin …` у сесії). Дає скіли `unity-cli`, `unity-pipeline`.
5. Context7 MCP у Claude Code (конектор claude.ai або плагін `context7`). Бібліотека Unity 6: `/websites/unity_en-us_engine_6000_6`.
6. Перевірка: відкрити проєкт в Editor → `unity status --until-ready` → `ready`; `unity command script eval 'return UnityEngine.Application.unityVersion;' --project-path .` → `6000.6.8f1`. Повний каталог команд: `docs/cli-commands.txt`.

## Як запустити «сіру» битву (етап 1)
1. Відкрити проєкт в Unity 6000.6.8f1 (Hub) або переконатися, що Editor запущений: `unity status --project-path .`.
2. Дані (один раз): Tools → Arcane Towers → Create Default Data — створює `Assets/_Game/Data/**/*.asset` із цифрами §Р4/§Р6.
3. Сцена: Tools → Arcane Towers → Build Arena — перезаписує `Assets/_Game/Scenes/Arena.unity` (ручні правки сцени заборонені — правити `ArenaBootstrapper`).
4. Відкрити `Arena.unity` → Play. Ліворуч угорі dev-панель (лише при `ArenaConfig.showDebug = true` — з E6-T4 вимкнено; увімкнути прапорець в `Assets/_Game/Data/ArenaConfig.asset`, працює лише в Editor / Development Build): «P/E Warrior L/R» — спавн Воїна гравця/ворога на лівій/правій дорозі, «Kill E Tower L» — зруйнувати ліву ворожу башту, «x1/x4 speed» — швидкість.
5. Очікувано: Воїн іде своєю дорогою через міст, б'є найближчу допустиму ціль, башти стріляють по ньому; після знищення башти йде до фортеці. Зіткнень між юнітами немає. За балансом §Р6 самотній Воїн гине в перехресті башти й фортеці, не дійшовши до башти (тюнінг — етап 6).

Через CLI (агент), усі команди з `--project-path .`:
```
unity command editor.playmode start
unity command script eval 'UnityEngine.Application.runInBackground = true;'   # без фокусу кадри не йдуть
unity command script run --file AgentScripts/Stage1Scenarios.cs --entry ArcaneTowers.AgentScripts.Stage1Scenarios.Duel   # або .TowerPush
unity command capture game_view --output-path Screenshots/duel.png
unity command editor.playmode stop
```

## Як грати (етап 2)
1. Дані й сцена — як у розділі вище (Create Default Data → Build Arena; після зміни коду бутстрапера — Build Arena ще раз).
2. Відкрити `Assets/_Game/Scenes/Arena.unity` → Play. Стартове меню: рівень «Легко» (базовий випадковий ШІ) / «Нормально» / «Складно» (score-ШІ) → «Грати». Таймер 4:00, енергія 5 з 10 (+0,5/с, в останню хвилину +1/с).
3. Праворуч — 4 карти руки (2×2) і «Далі». Клік по карті → вибір (золота рамка); для військ підсвічуються зони розміщення на своїй половині біля доріг, під курсором — привид юніта або коло заклинання.
   ЛКМ по полю — зіграти: військо лише в зоні, заклинання будь-де в арені. ПКМ або Escape — скасувати вибір. Затемнена карта — бракує енергії.
4. Колода гравця: 6 карт (Воїн 3, Лучник 3 ×2, Голем 5, Дрон 4, Вогняна куля 4, Гоблін 3 (зі списом, додано даними в E7-T5); у ШІ замість нього — Лікування 3). Зіграна карта йде в кінець черги, на її місце приходить «наступна».
5. Кінець: знищена фортеця — одразу; інакше після 4:00 — хто знищив більше башт, потім більше сумарного HP споруд, інакше нічия.
   Екран результату: ПЕРЕМОГА / ПОРАЗКА / НІЧИЯ, причина, колонки «Ви | ШІ» (знищені башти, HP споруд), кнопки «Ще раз» (той самий рівень: енергія 5, повні HP, нова рука) і «Меню».
6. Ворог — ШІ вибраного рівня (грає тими самими картами за тими самими правилами). Dev-панель ліворуч угорі й лог ШІ в консолі — лише при `ArenaConfig.showDebug = true` (з E6-T4 вимкнено).

Через CLI (агент) — інтеграційні сценарії E2-T8 (`Time.timeScale = 8`):
```
unity command editor.playmode start
unity command script eval 'UnityEngine.Application.runInBackground = true;'
unity command script run --file AgentScripts/Stage2Match.cs --entry ArcaneTowers.AgentScripts.Stage2Match.ScriptedPush   # карти ліворуч кожні 4 с → Victory по часу
unity command script run --file AgentScripts/Stage2Match.cs --entry ArcaneTowers.AgentScripts.Stage2Match.Idle           # нічого не грати → Draw
unity command script eval 'UnityEngine.Object.FindAnyObjectByType<ArcaneTowers.UI.UIManager>().EndScreen.RestartButton.onClick.Invoke();'
unity command editor.playmode stop
```

## Як виглядає гра (етап 8 — полір графіки)
Арт-біблія, палітра й оцінка «до/після» (13/30 → 24/30) — `docs/ART-BIBLE.md`. Кадри (1920×1080):

| До (E8-T1) | Після (E8-T6) |
|---|---|
| ![меню до](Screenshots/keep/E8-T1-before-menu.png) | ![меню після](Screenshots/keep/E8-T6-after-menu.png) |
| ![бій до](Screenshots/keep/E8-T1-before-battle.png) | ![бій після](Screenshots/keep/E8-T6-after-battle.png) |
| ![результат до](Screenshots/keep/E8-T1-before-end.png) | ![результат після](Screenshots/keep/E8-T6-after-end.png) |

Фінальні кадри `v1.0` (E7-T7): ![перемога](Screenshots/keep/E7-T7-victory.png) ![поразка](Screenshots/keep/E7-T7-defeat.png) ![нічия](Screenshots/keep/E7-T7-draw.png)
![куля й руйнування](Screenshots/keep/E7-T7-fireball-destruction.png) ![остання хвилина](Screenshots/keep/E7-T7-final-minute.png)

Моменти бою: ![фаєрбол](Screenshots/keep/E8-T4-busy.png) ![привид розміщення](Screenshots/keep/E8-T4-ghost.png) ![Бій!](Screenshots/keep/E8-T5-fight.png) ![перемога](Screenshots/keep/E8-T5-victory.png)

## Як зібрати білд (E6-T4)
Лише Windows x64. Збирається одна сцена `Assets/_Game/Scenes/Arena.unity` у `Build/Windows/ArcaneTowers.exe` (папка `Build/` у `.gitignore`).
Перед білдом `BuildScript.ApplyPlayerSettings()` виставляє Player Settings гри: назва «Arcane Towers», вікно 1920×1080 (Windowed), Run In Background,
іконка-замок `Assets/_Game/Art/Icon/AppIcon.png` (Tiny Swords, CC0; генерується з `Castle_Blue.png` тим самим кодом, що й іконки карт); splash Unity — типовий.
- З відкритого Editor-а: Tools → Arcane Towers → Build Windows. Агент: `unity command script eval --timeout 1200 --code 'ArcaneTowers.Editor.BuildScript.BuildWindows();' --project-path .`.
  Підсумок у консолі: `BuildScript: Succeeded → …, N МБ, T с, помилок 0, попереджень 0`.
- При закритому Editor-і (CI):
  ```
  unity build . --target StandaloneWindows64 --output-path Build/Windows/ArcaneTowers.exe --execute-method ArcaneTowers.Editor.BuildScript.BuildWindows
  ```
  Шлях приходить у метод аргументом `-buildOutput`; лог — `Logs/build-*.log`. Без `--execute-method` CLI збирає вбудованим способом усі сцени з Build Settings (разом із шаблонною SampleScene).
- Білд E6-T4 (2026-11-08): 226,2 МБ, 99 с, 0 помилок, 0 попереджень.
- Білд E8-T6 (2026-11-28, після полірування графіки): 265,8 МБ, 34 с, 0 помилок, 0 попереджень.
- Білд E8-T9 (2026-11-28, друге коло графіки за UI/UX-рецензіями): 270,4 МБ, 34 с, 0 помилок, 0 попереджень. Це і є реліз **`v1.0`**: після `v0.8-ui-polish` код і налаштування не змінювались (етап 7 — лише документи).
- Білд v1.2 (2026-11-28, баланс Гобліна: HP 550, б'є й споруди; правки рецензії v1.2: сланцевий Голем, «Знищено споруд» з фортецею): 271 МБ, 0 помилок, 0 попереджень.
- Білд v1.1 (2026-11-28, Гоблін у колоді гравця): 270,6 МБ, 0 помилок, 0 попереджень.

## Як запустити білд
1. `Build\Windows\ArcaneTowers.exe` (поруч `ArcaneTowers_Data/`, `UnityPlayer.dll` та `MonoBleedingEdge/` — переносити папку цілком).
2. Вікно 1920×1080. Меню рівнів → «Грати» → матч 4:00 → екран результату → «Ще раз» (той самий рівень) або «Меню» (вибір рівня).
3. Dev-панелі в білді немає (вирізана `#if UNITY_EDITOR || UNITY_ENABLE_CHECKS`), лог ШІ вимкнено (`showDebug = false`).
   Лог гравця: `%USERPROFILE%\AppData\LocalLow\Student\Arcane Towers\Player.log`.
