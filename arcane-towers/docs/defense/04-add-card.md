# Нова карта без правки коду (E7-T5)

Правило проєкту: **нова карта = нові `.asset` + запис у колоді; C# не змінюється.** У E7-T5 це перевірено на практиці картою «Списник».

## Що зроблено в перевірці (2026-11-28)

Агент-скрипт `AgentScripts/AddSpearman.cs` (поза `Assets/`, лише викликає `AssetDatabase` і `SerializedObject` — те саме, що Ctrl+D та Inspector руками):

| Крок | Що | Як |
|---|---|---|
| 1 | `Data/Units/Spearman.asset` | копія `Warrior.asset`: «Списник», HP 700, шкода 80, `attackRange` 1,6, `attackInterval` 1,0, `targets` Ground \| Air |
| 2 | `Prefabs/Units/Spearman_{Player,Enemy}.prefab` | копії префабів Воїна, у дочірньому `Body` — бронзовий колір спрайта |
| 3 | `Data/Cards/Spearman.asset` | копія `Cards/Warrior.asset`: `cardId` spearman, «Списник», ціна 3, `unit` → Spearman |
| 4 | іконка `Art/CardIcons/spearman.png` (+ сіра `_off`) | Tools → Arcane Towers → Build Card Icons — той самий генератор, що для всіх карт (кадр тіла з префаба) |
| 5 | `Data/Decks/PlayerDeck.asset` | Лікування → Списник (колода лишилась 6 карт) |

Результат у Play (`Screenshots/keep/E7-T5-hand.png`, `Screenshots/keep/E7-T5-field.png`):
- карта «Списник» з бронзовою іконкою прийшла в руку й зіграна звичайним `PlayerInputController.TryPlayAt` → `PlayResult.Ok`;
- на полі бронзовий Списник пішов на ворожого Дрона біля мосту: `Spearman[Player] state=Attacking target=Drone`, у Дрона HP **220 / 380** — два удари по 80.
  Воїн із маскою `Ground | Building` Дрона не бачить узагалі, а Списник з маскою `Ground | Air` — бачить. Різниця лише в даних.

`git diff --stat` під час експерименту (код гри — 0 файлів `.cs`):

```
 Assets/_Game/Data/Decks/PlayerDeck.asset |      2 +-
 Assets/_Game/Scenes/Arena.unity          | (перегенерована білдером сцена)
?? Assets/_Game/Art/CardIcons/spearman.png, spearman_off.png
?? Assets/_Game/Data/Cards/Spearman.asset
?? Assets/_Game/Data/Units/Spearman.asset
?? Assets/_Game/Prefabs/Units/Spearman_Enemy.prefab, Spearman_Player.prefab
```

Тести з доданим Списником: **245 / 246**. Упав один: `UiSkinTests.AllCards_HaveIcons128` — `Expected: 6, But was: 7`.

## Що «зашито» і де (чесно для захисту)

1. **Тест рахував карти в папці.** `UiSkinTests.cs` перевіряв `Assert.AreEqual(6, guids.Length)` для всіх `CardData` у `Data/Cards`. Правило GDD — «у **колоді** 6 карт», а не «у грі існує 6 карт».
   Гра працювала, а тест закладав зайве припущення. Виправлено на `Assert.GreaterOrEqual(guids.Length, 6)` — тепер нова карта даними не ламає жодного тесту.
2. **Колір із `UnitData.tintPlayer` не діє на чужий готовий префаб.** Tint «запікається» в префаб, коли його генерує `UnitPrefabBuilder` (лише для 8 записів `UnitVisualSpec.All`).
   Тому для іншого кольору треба **дублювати префаб** і поміняти колір у `Body` (крок 2), а не лише поле в `UnitData`.
3. **Нова анімація** (новий аркуш спрайтів) потребує запису в `UnitVisualSpec.All` (Editor-код). З готовими анімаціями іншого юніта — без коду.
4. Списник за тікетом мав `targets` Ground | Air — **без Building**, тож башту не бив: доходив до неї й стояв. У v1.2 (баланс) додано Building і HP 700 → 550 — лише дані (`docs/BALANCE.md`).

Після перевірки експеримент спершу відкотили, а потім за рішенням користувача (2026-11-28) **Списника лишили в грі**: `AddSpearman.Add` ще раз, у тесті
`UiSkinTests.AllCards_HaveIcons128` перевірка `AreEqual(6, …)` замінена на `GreaterOrEqual(…, 6)` — це правка **тесту**, не гри. Тести знову **246 / 246**, PlayMode зелений.
Колода гравця тепер: Воїн, Лучник, Голем, Дрон, Вогняна куля, **Списник** (Лікування лишилось у колоді ШІ).
Перевірка exe показала: бронзовий Воїн «без списа». Тому Списник отримав **власний вигляд** — гобліна зі списом (`SpearmanSheetBuilder`: з аркуша гобліна з факелом прибрано вогонь
і домальовано наконечник; кліпи й префаби генеруються як для інших юнітів, `visualScale` 1,55, tint білий). Це вже Editor-код — підтверджує п. 3 нижче: **нова анімація = код білдера**,
а сама карта й бій лишились чистими даними. Назву в грі змінено на **«Гоблін»** (`displayName` у `Units/` і `Cards/Spearman.asset`; файли лишились `Spearman`). Увага: Tools → Arcane Towers → Create Default Data
перезаписує `PlayerDeck` стандартними 6 картами — після нього знову постав Списника замість Лікування (або `AddSpearman.Add` на чистому проєкті).

## Як повторити руками в Unity (≈ 5 хвилин, без коду)

1. **Юніт.** Project → `Assets/_Game/Data/Units/Warrior.asset` → Ctrl+D → перейменувати на `Spearman`. В Inspector: `displayName` «Списник», `maxHp` 700, `damage` 80,
   `attackInterval` 1, `attackRange` 1,6, `targets` — Ground, Air (і Building, якщо має бити башти). `attackRange` має бути ≤ `sightRange` (інакше впаде `UnitDataValidationTests`).
2. **Вигляд.** `Assets/_Game/Prefabs/Units/Warrior_Player.prefab` → Ctrl+D → `Spearman_Player.prefab`; відкрити префаб, вибрати `Body`, у `SpriteRenderer.Color` поставити інший колір. Те саме для `Warrior_Enemy`.
   У `Spearman.asset` перетягнути ці префаби в `visualPrefabPlayer` / `visualPrefabEnemy`.
3. **Карта.** `Assets/_Game/Data/Cards/Warrior.asset` → Ctrl+D → `Spearman`. `cardId` spearman (унікальний!), `displayName` «Списник», `cost` 3, `unit` → `Spearman.asset`.
4. **Іконка.** Tools → Arcane Towers → Build Card Icons — створить `Art/CardIcons/spearman.png` з тіла префаба й підставить у `icon` (і сіру `iconDisabled`).
5. **Колода.** `Assets/_Game/Data/Decks/PlayerDeck.asset` → у списку `cards` замінити Лікування на Списника. Карт має лишитися 6 (`DeckData` попередить у консолі, якщо ні).
   Щоб ним грав і ШІ — те саме в `EnemyDeck.asset`.
6. **Перевірити.** Tools → Arcane Towers → Build Arena (атлас підхопить нову іконку) → Play → «Грати» → дочекатися Списника в руці → поставити у своїй зоні.
7. **Тести.** Test Runner → EditMode — усі зелені (після виправлення `UiSkinTests`; `UnitDataValidationTests` перевірить числа нового юніта).
8. **Відкат.** Повернути Лікування в колоду й видалити створені асети (або `git checkout` + видалити нові файли).

Питання викладача, до яких готуватись:
- «Чому для нової карти не треба коду?» — Логіка читає лише дані: `CardPlayService` бере `card.cost`, `card.kind`, `card.unit`; `UnitFactory.SpawnCard` — `spawnCount`, `spawnSpread`, префаби;
  бій — `UnitData` (числа й маска `targets`); ШІ оцінює карту за `cost`, `kind`, `targets`. Жодного `if (card == …)` у коді.
- «А якщо карта з новою механікою (наприклад, щит)?» — Тоді потрібен код: нове поле в `UnitData`/`SpellData` і логіка, що його читає. «Без коду» — лише нові комбінації наявних механік.
