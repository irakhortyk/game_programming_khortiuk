# Репетиція 2 — економіка, правила матчу, заклинання (E7-T3)

Формат той самий, що в `01-battle-core.md`: для кожного класу — (а) простими словами, (б) «що станеться, якщо…», (в) ключові рядки, (г) питання викладача.
Номери рядків — станом на тег `v0.8-ui-polish`, звірені скриптом.

| Клас | Файл | Роль одним реченням |
|---|---|---|
| `EnergyBank` | `Assets/_Game/Scripts/Match/EnergyBank.cs` | енергія однієї сторони: нарахування, стеля 10, списання |
| `Deck` | `Assets/_Game/Scripts/Cards/Deck.cs` | 6 карт: 4 у руці, 2 у черзі, цикл розіграшу |
| `CardData` / `DeckData` | `Assets/_Game/Scripts/Cards/CardData.cs`, `DeckData.cs` | дані карти й колоди (ScriptableObject, без логіки) |
| `CardPlayService` | `Assets/_Game/Scripts/Match/CardPlayService.cs` | єдиний шлях «зіграти карту» для гравця і ШІ |
| `DeployRules` | `Assets/_Game/Scripts/Match/DeployRules.cs` | чисті правила: де можна ставити військо, де — заклинання |
| `PlayerInputController` | `Assets/_Game/Scripts/UI/PlayerInputController.cs` | миша/клавіатура гравця → вибір карти → `TryPlay` |
| `SpellCaster` | `Assets/_Game/Scripts/Cards/SpellCaster.cs` | застосовує заклинання з затримкою, шкода / лікування |
| `SpellArea` | `Assets/_Game/Scripts/Cards/SpellArea.cs` | чиста вибірка цілей у радіусі |
| `MatchRules` | `Assets/_Game/Scripts/Match/MatchRules.cs` | чиста функція: хто переміг (або матч триває) |
| `GameManager` | `Assets/_Game/Scripts/Match/GameManager.cs` | стан матчу, таймер 4:00, енергія обох сторін, кінець матчу |
| `MatchSettings` | `Assets/_Game/Scripts/Match/MatchSettings.cs` | вибраний рівень ШІ, що переживає перезавантаження сцени |

Шлях одного розіграшу: `PlayerInputController.Update` (клік) → `TryPlayAt` → `CardPlayService.TryPlay` → `DeployRules` (зона) → `EnergyBank.TrySpend` →
`Deck.Play` → `UnitFactory.SpawnCard` або `SpellCaster.Cast` → `GameEvents.RaiseCardPlayed`. ШІ йде тим самим `TryPlay`, лише без миші.

---

## 1. EnergyBank

**(а) Простими словами.** Звичайний клас (не компонент) — «гаманець» енергії однієї сторони. Старт 5, максимум 10. Кожен крок додає `dt × швидкість`:
0,5 за секунду перші 180 с, далі 1,0 за секунду. Понад 10 не накопичує (зайве рахує як «згоріле» — для звіту балансу). Карту можна зіграти,
лише якщо енергії ≥ ціни; тоді вона списується. Енергія — `float`, тому смуга в HUD повзе плавно, а гравцеві показується ціла частина.

**(б) Що станеться, якщо…**
- …прибрати гілку, що ділить крок навпіл на межі 180 с? Крок, який почався на 179,99 с і закінчився на 180,01 с, нарахувався б повністю за однією швидкістю —
  похибка мізерна в грі, але тест `Tick_CrossingDoubleRateAt_SplitsStep` ловить її, а симулятор балансу з великим `dt` помилявся б помітно.
- …у `TrySpend` прибрати перевірку `cost < 0`? Карта з від'ємною ціною (помилка в `.asset`) **додавала** б енергію при розіграші — нескінченна економіка.

**(в) Ключові рядки.**
- `EnergyBank.cs:57-59` — до 180 с: `gained = dt * _rateNormal;` (0,5/с).
- `EnergyBank.cs:61-63` — після 180 с: `gained = dt * _rateFast;` (1,0/с) — **тут енергія стає 1/с**.
- `EnergyBank.cs:65-68` — крок, що перетинає межу, ділиться на дві частини.
- `EnergyBank.cs:100` — `Mathf.Clamp(value, 0f, _max)` — стеля 10 і підлога 0.
- `EnergyBank.cs:84` — `return _current >= cost;` — чи вистачає на карту.

**(г) Питання викладача.** «Де задано 0,5 і 1,0? Покажіть, що це не магічні числа.» — У коді лише поля `_rateNormal` / `_rateFast`; значення приходять
з `MatchRulesData` через конструктор (`EnergyBank.cs:43-44`), а в асет їх записує `DefaultDataCreator.cs:189-192` (5, 10, 0,5, 1,0). Змінити — правкою `.asset` без коду.

---

## 2. Deck

**(а) Простими словами.** Колода однієї сторони на матч. На старті 6 карт тасуються (Фішер–Єйтс на `System.Random` із seed), перші 4 — у руку, 2 — у чергу.
Коли граєш карту зі слота `i`, у цей самий слот одразу приходить перша карта з черги, а зіграна йде в кінець черги. Слоти руки стабільні: картка не «стрибає» в інший слот.

**(б) Що станеться, якщо…**
- …тасувати через `UnityEngine.Random`? Порядок карт при «Ще раз» з тим самим seed був би іншим — тест `SameSeed_SameOrder` упав би, а симулятор балансу втратив би відтворюваність.
- …класти зіграну карту на **початок** черги? Вона повернулась би в руку вже наступним розіграшем — гравець міг би грати одну сильну карту майже без перерви, правило §5 порушене.

**(в) Ключові рядки.**
- `Deck.cs:16-17` — `DeckSize = 6`, `HandSize = 4` (§5).
- `Deck.cs:69-71` — `played = _hand[i]; _hand[i] = _queue.Dequeue(); _queue.Enqueue(played);` — увесь цикл карт.
- `Deck.cs:79-84` — тасування Фішера–Єйтса.

**(г) Питання викладача.** «Що буде з рукою після 6 розіграшів?» — Черга працює як конвеєр: кожна з 6 карт буде зіграна рівно раз, і стан повториться
(той самий набір у руці). Це перевіряє тест `SixPlays_EachCardPlayedOnce_ReturnsToSameCycle` (`DeckTests.cs:73`).

---

## 3. CardData / DeckData

**(а) Простими словами.** Контейнери даних (ScriptableObject) без логіки. `CardData`: id, назва, ціна, іконка, вид (`Troop` / `Spell`); для війська — який юніт
і скільки (`spawnCount`, `spawnSpread`), для заклинання — `SpellData`. `DeckData` — просто список із 6 карт; у редакторі попереджає, якщо карт не 6.
Саме тому нову карту можна додати без коду: новий `.asset` і рядок у `DeckData`.

**(б) Що станеться, якщо…**
- …у `DeckData` покласти 5 карт? Редактор покаже попередження (`DeckData.cs:20-22`), а в грі конструктор `Deck` кине `ArgumentException` (`Deck.cs:38-40`) — матч не почнеться,
  помилку видно одразу, а не посеред гри.
- …Лучнику поставити `spawnCount = 3`? Без жодного рядка коду карта «Лучник» ставитиме трьох лучників по колу (`UnitFactory.SpawnCard`).

**(в) Ключові рядки.**
- `CardData.cs:19` — `public int cost;` — ціна в енергії.
- `CardData.cs:22` — `public CardKind kind;` — військо чи заклинання; від цього залежить гілка в `CardPlayService.cs:40-50`.
- `DeckData.cs:15` — `public List<CardData> cards`.

**(г) Питання викладача.** «Чому поля в даних `public`, якщо в стилі коду `[SerializeField] private`?» — Свідомий виняток (рішення E1-T1, записаний у CLAUDE.md):
ScriptableObject даних — пасивні контейнери, які заповнює `DefaultDataCreator` і Inspector; логіки в них нема, захищати нічого.

---

## 4. CardPlayService

**(а) Простими словами.** Єдина «каса», через яку грають карти обидві сторони. Порядок перевірок: матч іде? → військо — у своїй зоні, заклинання — в межах арени? →
вистачає енергії? Лише після всіх перевірок: списати енергію, прокрутити колоду, поставити юнітів або кинути заклинання, кинути подію `CardPlayed`.
Якщо хоч одна перевірка не пройшла — повертає причину (`PlayResult`) і **нічого не змінює**.

**(б) Що станеться, якщо…**
- …поміняти місцями перевірку зони й `TrySpend`? При кліку в заборонену зону енергія вже списалась би, а карта не зіграна — гравець втрачав би енергію за помилковий клік.
- …ШІ грав би не через `TryPlay`, а викликав `SpawnCard` напряму? Він міг би ставити юнітів на нашу половину й без енергії — правила були б різні для гравця й ШІ.

**(в) Ключові рядки.**
- `CardPlayService.cs:34-36` — матч не `Playing` → `MatchNotRunning`.
- `CardPlayService.cs:40-50` — військо: `TryGetDeployLane`, заклинання: `IsInsideArena`.
- `CardPlayService.cs:51-53` — `if (!side.Energy.TrySpend(card.cost)) return PlayResult.NotEnoughEnergy;`.
- `CardPlayService.cs:55-62` — `Deck.Play`, потім спавн або `Spells.Cast`.

**(г) Питання викладача.** «Як гравець дізнається, чому карту не зіграно?» — `PlayerInputController.TryPlayAt` кидає `PlayRejected` з причиною (`PlayerInputController.cs:94`);
HUD трясе картку й червонить ціну, звук грає «відмову». Сам сервіс про UI не знає.

---

## 5. DeployRules

**(а) Простими словами.** Чисті статичні функції без стану. `IsInsideArena` — точка в межах прямокутника арени 18×32. `TryGetDeployLane` — точка в одній із двох зон
своєї половини, і заодно: яка це дорога (лівий чи правий юніт піде). Зони гравця задані в `ArenaConfig`, зони ворога — їхнє дзеркало по осі y.
Ті самі функції використовують і гравець, і ШІ, і підсвітка зон, і привид розміщення.

**(б) Що станеться, якщо…**
- …для ворога не дзеркалити зону? ШІ «вважав» би своїми зони на нашій половині й ставив би юнітів прямо біля наших башт.
- …розширити зону гравця до y = +2 (за річку)? Гравець міг би ставити військо одразу на ворожій половині — правило §Р4 порушене; змінюється лише `ArenaConfig.asset`, без коду.

**(в) Ключові рядки.**
- `DeployRules.cs:18` — `Mathf.Abs(point.x) <= cfg.HalfWidth && Mathf.Abs(point.y) <= cfg.HalfHeight`.
- `DeployRules.cs:24-33` — перевірка лівої, потім правої зони, повертає дорогу.
- `DeployRules.cs:41-42` — зона гравця або `ArenaConfig.Mirror(zone)` для ворога; дзеркало — `ArenaConfig.cs:53-56`.
- `DefaultDataCreator.cs:178-179` — зони гравця x ∈ [−8; −3] і [3; 8], y ∈ [−15; −2].

**(г) Питання викладача.** «Чому заклинання можна кидати будь-де, а військо — ні?» — Так у GDD (§Р4): для `Spell` `CardPlayService` перевіряє лише межі арени (`CardPlayService.cs:47`),
для `Troop` — зону своєї половини (`CardPlayService.cs:42`).

---

## 6. PlayerInputController

**(а) Простими словами.** Єдине місце, де гра читає мишу й клавіатуру (новий Input System, `Mouse.current`). Клік по картці HUD вибирає слот; ЛКМ по полю перетворює екранну
точку у світову і викликає `CardPlayService.TryPlay`; ПКМ або Esc — скасувати вибір. Кліки по UI (кнопки, картки) у поле не «пролітають». Поки вибрано військо — видно зони;
під курсором — привид юніта або коло заклинання.

**(б) Що станеться, якщо…**
- …прибрати перевірку `IsPointerOverGameObject`? Клік по картці в руці одночасно вибирав би її **і** намагався зіграти попередню вибрану карту в точці під HUD.
- …використати `Input.GetMouseButtonDown`? Старий ввід заборонений у проєкті: `activeInputHandler: 1` (лише новий Input System, `ProjectSettings.asset`), тож виклик кинув би `InvalidOperationException` у рантаймі.

**(в) Ключові рядки.**
- `PlayerInputController.cs:116-120` — ПКМ / Esc → `ClearSelection`.
- `PlayerInputController.cs:127-129` — клік по UI ігнорується.
- `PlayerInputController.cs:131-132` — `ScreenToWorldPoint` → `TryPlayAt`.
- `PlayerInputController.cs:87-95` — успіх знімає вибір, відмова кидає `PlayRejected` і вибір лишає.
- `PlayerInputController.cs:103` — зони видно лише для `CardKind.Troop`.

**(г) Питання викладача.** «Чому тут є `Update`, якщо в Unit його немає?» — Ввід — дозволений виняток правил (§Р1): він не логіка бою, а читання пристроїв раз на кадр.
Сама дія все одно йде через чистий `CardPlayService.TryPlay`, тому її можна тестувати без миші (`PlayerInputControllerTests`).

---

## 7. SpellCaster

**(а) Простими словами.** Компонент на Systems, що реєструється в `BattleLoop`. `Cast` одразу кидає подію (для звуку й VFX) і або спрацьовує миттєво (Лікування, затримка 0),
або ставить заклинання в чергу з затримкою (Вогняна куля — 0,6 с). На спрацюванні: шкода — усім **ворогам** у радіусі, спорудам множена на `buildingDamageMultiplier`;
лікування — лише **своїм юнітам**. Свого не поранить (немає friendly fire).

**(б) Що станеться, якщо…**
- …у `Tick` перебирати список з початку й видаляти через `RemoveAt(i)`? Після видалення елемент `i+1` зсунувся б на місце `i` і був би пропущений у цьому кроці —
  два заклинання з однаковим таймером спрацювали б у різних кадрах. Тому перебір з кінця (`SpellCaster.cs:45`).
- …`buildingDamageMultiplier` поставити 1? Вогняна куля знімала б з башти 350 замість 87,5 — дві кулі майже знищують башту; баланс (E6-T2) свідомо зменшив до ×0,25.

**(в) Ключові рядки.**
- `SpellCaster.cs:33-39` — подія одразу; без затримки — `Resolve`, інакше в чергу.
- `SpellCaster.cs:67` — шкода: `CollectInRadius(point, radius, TeamUtil.Opposite(caster), true, …)` — лише вороги, разом зі спорудами.
- `SpellCaster.cs:70` — спорудам `damage * buildingDamageMultiplier`.
- `SpellCaster.cs:79` — лікування: `CollectInRadius(point, radius, caster, false, …)` — лише свої, **без споруд**.
- `DefaultDataCreator.cs:58-59` — Вогняна куля 350 / радіус 2,5 / затримка 0,6 / спорудам ×0,25; Лікування +350 / радіус 3,0.

**(г) Питання викладача.** «Чому заклинання не лікує башту?» — `ApplyHeal` передає `includeBuildings = false` (`SpellCaster.cs:79`), і `SpellArea` відкидає всіх з `Kind == Building`
(`SpellArea.cs:30-32`). Це правило GDD: лікування — для війська, а не для споруд (інакше матч міг би тягнутись нескінченно).

---

## 8. SpellArea

**(а) Простими словами.** Чиста функція: дали точку, радіус, «яка команда» (або будь-яка), чи брати споруди, і список — отримали всіх живих, чий **край** тіла в радіусі.
Повертає новий список-копію, тому, коли куля когось убиває посеред проходу, перебір не ламається.

**(б) Що станеться, якщо…**
- …міряти до центру, а не до краю (`- t.Radius`)? Фортеця (радіус 1,0) і Голем (0,7) «зменшились» би для заклинань: кулею в край фортеці не можна було б влучити.
- …повертати не копію, а йти по `UnitRegistry.All` і бити одразу? Смерть цілі знімає її з реєстру посеред `foreach` — `InvalidOperationException: Collection was modified`.

**(в) Ключові рядки.**
- `SpellArea.cs:22-25` — мертвих відкидає.
- `SpellArea.cs:26-33` — фільтр команди й споруд.
- `SpellArea.cs:34` — `Vector2.Distance(center, t.Position) - t.Radius > radius` — відстань до краю.

**(г) Питання викладача.** «Хто ще користується `SpellArea`, крім заклинань?» — ШІ: оцінює скупчення ворогів для вибору точки Вогняної кулі, і привид розміщення
підсвічує ті самі цілі (`DeployPreview`) — одна функція, тому підказка завжди збігається з реальним результатом.

---

## 9. MatchRules

**(а) Простими словами.** Чиста статична функція «хто переміг». На вхід — два зрізи (`SideSnapshot`: жива фортеця, сума HP споруд, скільки ворожих башт знищено) і чи вийшов час.
Порядок: обидві фортеці впали → нічия; впала наша → поразка; впала ворожа → перемога; час не вийшов → матч триває; інакше — більше знищених башт;
при рівності — більше сумарне HP споруд; і тільки потім — нічия.

**(б) Що станеться, якщо…**
- …переставити перевірку `!timeUp` вище за фортеці? Зруйнована фортеця не закінчувала б матч до 4:00 — правило §1 «фортеця впала → кінець одразу» порушене.
- …порівнювати HP через `==` замість `Mathf.Approximately`? Рівні по суті 4412,0 і 4411,9999 дали б перемогу одній стороні через похибку float, а не нічию.

**(в) Ключові рядки.**
- `MatchRules.cs:17-28` — фортеці (обидві → нічия, одна → перемога другої).
- `MatchRules.cs:29-31` — час не вийшов → `None`.
- `MatchRules.cs:33-35` — більше знищених башт.
- `MatchRules.cs:38-40` — більше сумарне HP споруд.
- `MatchRules.cs:42` — інакше `Draw`.

**(г) Питання викладача.** «Як рахується нічия?» — Або обидві фортеці впали в одному кроці (`MatchRules.cs:17-19`), або час вийшов і рівні і кількість знищених башт,
і сумарне HP споруд (з допуском `Approximately`, `MatchRules.cs:38`). Зріз для цього збирає `GameManager.Snapshot` (`GameManager.cs:111-128`).

---

## 10. GameManager

**(а) Простими словами.** «Суддя» матчу. Тримає стан (`Ready` → `Playing` → `Ended`), рахує секунди від старту (4:00 = 240 с), щокроку нараховує енергію обом сторонам,
о 180 с один раз кидає «остання хвилина», збирає зріз обох сторін і питає `MatchRules`. Щойно правила сказали результат — стан `Ended`, подія `MatchEnded`;
після цього `Tick` нічого не робить, а `BattleLoop` перестає крокувати бій.

**(б) Що станеться, якщо…**
- …не обрізати `_elapsed` до `matchDuration` при `timeUp`? Таймер у HUD міг би показати «-0:01» на останньому кадрі, а «остання хвилина» залежна логіка — зайвий хвіст секунди.
- …обидві колоди тасувати одним seed? Гравець і ШІ отримали б однаковий порядок карт — гра стала б передбачуваною; тому ворогу `seed + 1` (`GameManager.cs:60`).

**(в) Ключові рядки.**
- `GameManager.cs:59-60` — створення сторін: енергія з `MatchRulesData`, колода з `DeckData` і `System.Random(seed)`.
- `GameManager.cs:90-92` — час і енергія обох сторін.
- `GameManager.cs:93-97` — подія останньої хвилини рівно раз.
- `GameManager.cs:98-107` — `timeUp`, `MatchRules.Evaluate`, `End`.
- `GameManager.cs:122-126` — HP мертвої башти 0; знищені ворожі башти рахуються для своєї сторони.

**(г) Питання викладача.** «Чому `Snapshot` рахує ворожі башти, а HP — свої?» — Бо правило §1 «перемагає той, хто знищив більше **ворожих** башт», а «сумарне HP споруд» —
це міцність **своїх**. Тому для сторони `team` HP береться з її споруд (`GameManager.cs:118-122`), а лічильник — з веж `enemy` (`GameManager.cs:123-125`).

---

## 11. MatchSettings

**(а) Простими словами.** Статичний «папірець», що переживає перезавантаження сцени: який рівень ШІ вибрано в меню (і, отже, чи ШІ розумний `ScoreBrain` чи простий `RandomBrain`).
«Ще раз» перезавантажує сцену — і вона бачить вибраний рівень, тож меню не показується. «Меню» чистить вибір — і сцена показує стартову панель.

**(б) Що станеться, якщо…**
- …зберігати рівень у полі `UIManager`, а не в статиці? Після `SceneManager.LoadScene` усі об'єкти сцени створюються заново — вибір губився б, «Ще раз» щоразу показував би меню.
- …не викликати `Clear` у «Меню»? Сцена після перезавантаження вважала б рівень вибраним і одразу запускала матч — у меню не потрапити.

**(в) Ключові рядки.**
- `MatchSettings.cs:15` — `SelectedProfile`; null = показати меню.
- `MatchSettings.cs:22-23` — вибір рівня й мозку ШІ з профілю.
- `MatchSettings.cs:29-30` — `Clear()` для повернення в меню.

**(г) Питання викладача.** «Це ж глобальний стан — чим він кращий за синглтон?» — Це не об'єкт із поведінкою, а дві властивості вибору перед матчем; логіка бою його не читає
(лише `ArenaInstaller` на старті й UI). Альтернатива — `DontDestroyOnLoad`-об'єкт, а це і є заборонений синглтон.

---

## Правило GDD → клас / метод → тест

| Правило GDD | Клас / метод (рядок) | Тест |
|---|---|---|
| Енергія: старт 5 (§4) | `EnergyBank` ctor (`EnergyBank.cs:40`) | `EnergyBankTests.Start_Is5` |
| +1 енергія за 2 с перші 3 хв (§4) | `EnergyBank.Tick` (`EnergyBank.cs:57-59`) | `EnergyBankTests.Tick_2sAtNormalRate_Plus1` |
| Остання хвилина: +1 за 1 с (§4) | `EnergyBank.Tick` (`EnergyBank.cs:61-63`) | `EnergyBankTests.Tick_AfterDoubleRateAt_Plus1PerSecond` |
| Межа 180 с усередині кроку | `EnergyBank.Tick` (`EnergyBank.cs:65-68`) | `EnergyBankTests.Tick_CrossingDoubleRateAt_SplitsStep` |
| Максимум 10, понад не накопичується (§4) | `EnergyBank.Set` (`EnergyBank.cs:100`) | `EnergyBankTests.Tick_60s_NotAboveMax_AndNoChangedAfterFull`, `EdgeCaseTests.Energy_9_9_Plus0_5_Is10_Not10_4` |
| Без енергії карту не зіграти (§5) | `EnergyBank.TrySpend` (`EnergyBank.cs:88-95`), `CardPlayService.TryPlay` (`CardPlayService.cs:51-53`) | `EnergyBankTests.TrySpend_NotEnough_FalseAndUnchanged`, `CardPlayServiceTests.NotEnoughEnergy_DeckUnchanged` |
| Карта за всю енергію — можна | `EnergyBank.CanAfford` (`EnergyBank.cs:84`, `>=`) | `EdgeCaseTests.Card_CostingExactlyAllEnergy_IsPlayed` |
| Колода 6, рука 4, черга 2 (§5) | `Deck` ctor (`Deck.cs:46-59`) | `DeckTests.Ctor_FourInHand_TwoInQueue_AllSixDistinct` |
| Зіграна — в кінець черги, слот бере першу з черги (§5) | `Deck.Play` (`Deck.cs:69-71`) | `DeckTests.Play_SlotGetsQueueHead_PlayedGoesToQueueTail`, `DeckTests.SixPlays_EachCardPlayedOnce_ReturnsToSameCycle` |
| Однаковий seed — однаковий порядок | `Deck.Shuffle` (`Deck.cs:79-84`) | `DeckTests.SameSeed_SameOrder` |
| Військо — лише в зонах своєї половини (§Р4) | `DeployRules.TryGetDeployLane` (`DeployRules.cs:22-36`) | `DeployRulesTests.Player_TryGetDeployLane`, `CardPlayServiceTests.Troop_OutsideZone_InvalidZone_NothingChanges` |
| Зони ворога — дзеркальні | `DeployRules.ZoneFor` (`DeployRules.cs:41-42`) | `DeployRulesTests.Enemy_ZonesMirrored`, `DeployRulesTests.ZoneFor_EnemyIsMirrorOfPlayer` |
| Заклинання — будь-де в арені (§Р4) | `DeployRules.IsInsideArena` (`DeployRules.cs:18`) | `CardPlayServiceTests.Spell_OnEnemyHalf_Ok`, `CardPlayServiceTests.Spell_OutsideArena_InvalidZone` |
| Поза матчем карту не зіграти | `CardPlayService.TryPlay` (`CardPlayService.cs:34-36`) | `CardPlayServiceTests.BeforeStart_MatchNotRunning` |
| Вогняна куля: вороги в радіусі після затримки (§Р6) | `SpellCaster.Cast/Tick/ApplyDamage` (`SpellCaster.cs:33-39`, `67`) | `SpellTests.Fireball_DamagesOnlyEnemiesInRadius_AfterDelay` |
| Куля спорудам — частка шкоди (§Р6) | `SpellCaster.ApplyDamage` (`SpellCaster.cs:70`) | `SpellTests.Fireball_EnemyTowerTakes140_OwnTowerUntouched` |
| Лікування: лише свої юніти, не вище max, миттєво (§Р6) | `SpellCaster.ApplyHeal` (`SpellCaster.cs:79-83`), `Health.Heal` | `SpellTests.Heal_RestoresOwnUnits_Immediately_CappedAtMax`, `SpellTests.Heal_SkipsEnemiesAndBuildings` |
| Мертвого не оживити | `SpellArea` (`SpellArea.cs:22-25`), `Health.Heal` | `EdgeCaseTests.Heal_DoesNotResurrectDeadUnit` |
| Радіус — до краю цілі | `SpellArea.CollectInRadius` (`SpellArea.cs:34`) | `SpellAreaTests.Radius_MeasuredToTargetEdge` |
| Фортеця впала → кінець одразу (§1) | `MatchRules.Evaluate` (`MatchRules.cs:21-28`) | `MatchRulesTests.PlayerFortressDead_EnemyWin`, `EdgeCaseTests.FortressKilledAt239_99_PlayerWin_NotTimeCount` |
| Обидві фортеці в одному кроці → нічия | `MatchRules.Evaluate` (`MatchRules.cs:17-19`) | `MatchRulesTests.BothFortressesDead_Draw_EvenIfTowersDiffer`, `EdgeCaseTests.BothFortressesDie_SameTick_Draw` |
| Час вийшов → більше знищених башт (§1) | `MatchRules.Evaluate` (`MatchRules.cs:33-35`) | `MatchRulesTests.TimeUp_MoreTowers_PlayerWin`, `GameManagerTests.TimeUp_PlayerDestroyedOneTower_PlayerWin` |
| Рівно башт → більше HP споруд (§1) | `MatchRules.Evaluate` (`MatchRules.cs:38-40`) | `MatchRulesTests.TimeUp_EqualTowers_MoreHp_PlayerWin` |
| Усе рівно → нічия (§1) | `MatchRules.Evaluate` (`MatchRules.cs:42`) | `MatchRulesTests.TimeUp_AllEqual_Draw`, `MatchRulesTests.TimeUp_NearlyEqualHp_Draw` |
| Матч 4:00, після кінця нічого не крокує (§1) | `GameManager.Tick` (`GameManager.cs:86-107`) | `GameManagerTests.TimeUp_AllEqual_EndsDraw_ThenTickDoesNothing` |
| Енергія обох сторін росте | `GameManager.Tick` (`GameManager.cs:91-92`) | `GameManagerTests.Tick_RegeneratesEnergyOfBothSides` |
| Зріз: HP своїх споруд, знищені ворожі башти | `GameManager.Snapshot` (`GameManager.cs:111-128`) | `GameManagerTests.Snapshot_CountsHpAndDestroyedEnemyTowers` |
| Відмова лишає вибір, успіх знімає | `PlayerInputController.TryPlayAt` (`PlayerInputController.cs:87-95`) | `PlayerInputControllerTests.TryPlayAt_Ok_ClearsSelection_HidesZones`, `PlayerInputControllerTests.TryPlayAt_Rejected_RaisesPlayRejected_KeepsSelection` |

Примітка: тест `Fireball_EnemyTowerTakes140` використовує власні тестові дані (×0,4 → 140); у грі після балансу E6-T2 множник ×0,25 (`DefaultDataCreator.cs:58`).
Шапка `SpellCaster.cs` ще згадує «×0,4» — історичний коментар, цифри беруться з `SpellData`.

---

## Квіз (15 питань)

1. Покажи, де енергія стає 1 за секунду.
2. Що буде з рукою після 6 розіграшів?
3. Як рахується нічия?
4. Чому заклинання не лікує башту?
5. Гравець має 9,9 енергії, крок дає +0,5. Скільки стане і де це обмеження?
6. Карта коштує 4, енергії рівно 4,0. Чи зіграється?
7. Клікнув військом на ворожу половину — що відбулося з енергією й колодою?
8. Чому Вогняна куля б'є не одразу, і де ця затримка задана?
9. Ворожа фортеця впала на 239,99 с, але гравець знищив менше башт. Хто переміг?
10. Що робить ПКМ і Esc?
11. Чому ШІ не може «чітерити» з енергією?
12. Звідки береться seed для тасування і навіщо `seed + 1`?
13. Як зробити, щоб остання хвилина почалась за 90 с до кінця, не чіпаючи код?
14. Чому «Ще раз» не показує меню, а «Меню» показує?
15. Вогняна куля вбиває юніта посеред перебору цілей. Чому гра не падає?

<details>
<summary>Відповіді</summary>

1. `EnergyBank.cs:61-63`: коли `elapsedMatchTime >= _doubleRateAt` (180 с), `gained = dt * _rateFast` (1,0/с з `MatchRulesData`, `DefaultDataCreator.cs:192`).
   Крок, що перетинає 180 с, ділиться на дві частини (`EnergyBank.cs:65-68`).
2. Кожна з 6 карт буде зіграна рівно раз, і цикл повториться — `Deck.Play` (`Deck.cs:69-71`) кладе зіграну в кінець черги; перевіряє `DeckTests.SixPlays_EachCardPlayedOnce_ReturnsToSameCycle`.
3. Обидві фортеці впали в одному кроці (`MatchRules.cs:17-19`), або час вийшов і рівні кількість знищених башт та сумарне HP споруд (`MatchRules.cs:33-42`, допуск `Mathf.Approximately`).
4. `SpellCaster.ApplyHeal` кличе `SpellArea.CollectInRadius(..., includeBuildings: false, ...)` (`SpellCaster.cs:79`), і `SpellArea.cs:30-32` відкидає `Building`.
5. 10,0: `Set` обрізає `Mathf.Clamp(value, 0f, _max)` (`EnergyBank.cs:100`), зайві 0,4 йдуть у `Wasted` (`EnergyBank.cs:70-74`). Тест — `EdgeCaseTests.Energy_9_9_Plus0_5_Is10_Not10_4`.
6. Так: `CanAfford` — це `_current >= cost` (`EnergyBank.cs:84`), рівність дозволена. Тест — `EdgeCaseTests.Card_CostingExactlyAllEnergy_IsPlayed`.
7. Нічого: зона перевіряється раніше за списання (`CardPlayService.cs:40-46` до `51-53`) → `InvalidZone`, енергія й колода без змін; HUD трясе картку через `PlayRejected`.
8. `SpellCaster.Cast` ставить її в `_pending` (`SpellCaster.cs:39`), `Tick` відлічує `TimeLeft` (`SpellCaster.cs:48-54`); 0,6 с задано в `SpellData.delay` (`DefaultDataCreator.cs:58`).
   Затримка — шанс противнику відвести юнітів.
9. Гравець: фортеця перевіряється раніше за час і башти (`MatchRules.cs:25-28`). Тест — `EdgeCaseTests.FortressKilledAt239_99_PlayerWin_NotTimeCount`.
10. Скасовують вибір карти (`PlayerInputController.cs:116-120`): зони й привид ховаються.
11. ШІ грає тим самим `CardPlayService.TryPlay` з власною `PlayerSide` (своя `EnergyBank`, своя `Deck`) — та сама перевірка зони й енергії (`CardPlayService.cs:40-53`).
12. `ArenaInstaller` передає seed у `GameManager.Init`; гравець тасує з `System.Random(seed)`, ШІ — з `seed + 1` (`GameManager.cs:59-60`), щоб порядок карт не збігався.
13. У `MatchRules.asset` поставити `doubleRateAt = 150` (240 − 90). `GameManager.IsDoubleRate` (`GameManager.cs:44`) і `EnergyBank` беруть значення з даних; банер і червоний таймер підуть самі.
14. «Ще раз» лишає `MatchSettings.SelectedProfile` (`MatchSettings.cs:15`) — після перезавантаження сцени рівень уже вибрано, матч стартує одразу; «Меню» кличе `Clear()` (`MatchSettings.cs:29-30`) → null → меню.
15. `SpellArea.CollectInRadius` повертає новий список-копію (`SpellArea.cs:18`), а `ApplyDamage` перебирає саме його (`SpellCaster.cs:67-72`); зняття мертвого з `UnitRegistry` копію не чіпає.
    Тест — `SpellTests.Fireball_KillsLowUnit_WithoutBreakingLoop`.

</details>
