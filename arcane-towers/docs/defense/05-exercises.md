# Вправи для захисту (E7-T6)

На захисті просять чотири речі: змінити параметр юніта, додати карту на основі наявної, змінити правило вибору цілі, знайти й виправити помилку.
Кожна вправа: умова → підказка → де дивитися → як перевірити → розв'язок під спойлером. Спершу пробуй сам, потім відкривай.
Після тренування поверни все як було: `git checkout -- .` і видали нові файли (`git status` покаже їх як `??`).

---

## Вправа 1. Зробити Голема швидшим на 20 % (лише дані)

**Умова.** Голем зараз іде 0,6 тайла/с. Зробити на 20 % швидшим, не торкаючись жодного `.cs`.

**Підказка.** Швидкість юніта — це поле даних, а не константа в коді. Логіка читає її в кожному кроці руху.

**Де дивитися.** `Assets/_Game/Data/Units/Golem.asset` → поле `moveSpeed`; хто читає — `Unit.cs:116` і `Unit.cs:146` (`_data.moveSpeed`).

**Як перевірити.** Play → поставити Голема → він помітно швидше доходить до моста. Тести: EditMode зелені (`UnitDataValidationTests` перевіряє лише `moveSpeed > 0`).

<details>
<summary>Розв'язок</summary>

Inspector → `Golem.asset` → `moveSpeed` = 0,6 × 1,2 = **0,72**. Нічого більше. Код читає `_data.moveSpeed` (`Unit.cs:116`, `Unit.cs:146`), тому зміна діє на всіх Големів обох команд.
Увага: Tools → Arcane Towers → Create Default Data перезапише значення назад на 0,6 (`DefaultDataCreator.cs:52`) — щоб зміна була «назавжди», поправ і там 0.6f → 0.72f.

</details>

---

## Вправа 2. Додати карту «Велетень-лучник» (клон Лучника, 1 одиниця, HP ×3)

**Умова.** Нова карта: один великий лучник із потрійним HP. Без правки C#.

**Підказка.** Як у `04-add-card.md`: Ctrl+D на асетах юніта й карти. Карта «Лучник» ставить двох (`spawnCount`); тут — одного.

**Де дивитися.** `Data/Units/Archer.asset` (HP 260), `Data/Cards/Archer.asset` (`spawnCount`, `cost`), `Data/Decks/PlayerDeck.asset`, `docs/defense/04-add-card.md`.

**Як перевірити.** Build Arena → Play → карта в руці, ставить **одного** лучника з HP 780. Тести: упаде лише `UiSkinTests.AllCards_HaveIcons128` (рахує рівно 6 карт у папці — див. `04-add-card.md`).

<details>
<summary>Розв'язок</summary>

1. `Data/Units/Archer.asset` → Ctrl+D → `GiantArcher.asset`: `displayName` «Велетень-лучник», `maxHp` 260 × 3 = **780**, за бажанням `visualScale` 1,6 (лише вигляд — але для іншого вигляду потрібен
   дубльований префаб із більшим масштабом `Body`, бо масштаб «запечений» у префаб; найпростіше — лишити префаб Лучника).
2. `Data/Cards/Archer.asset` → Ctrl+D → `GiantArcher.asset`: `cardId` giantarcher, `displayName` «Велетень-лучник», `unit` → `GiantArcher`, **`spawnCount` 1**, `spawnSpread` 0, `cost` 4–5.
3. Tools → Arcane Towers → Build Card Icons (іконка), `PlayerDeck.asset` — замінити одну карту на нову (6 карт), Build Arena.
Код не змінюється: `UnitFactory.SpawnCard` бере `card.spawnCount` (`UnitFactory.cs:108-113`), бій — `UnitData`.

</details>

---

## Вправа 3. Лучник обирає ціль з найменшим HP, а не найближчу

**Умова.** Лучник має добивати поранених: серед цілей в огляді — та, у якої найменша частка HP; Воїн, Голем, Дрон, башти — як раніше (найближча).
Без «if це Лучник» у коді: правило — параметр даних.

**Підказка.** Новий enum `TargetPriority { Nearest, LowestHp }`, поле `priority` в `UnitData`, гілка в `TargetSelector.IsBetter`. Але `ITargetable` не знає HP —
потрібна властивість `HpFraction` в інтерфейсі і в усіх, хто його реалізує (`Unit`, `Tower`, тестовий `FakeTarget`). І новий тест.

**Де дивитися.** `Core/ITargetable.cs`, `Core/TargetSelector.cs:17` і `:62-69`, `Units/UnitCombat.cs:45`, `Units/UnitData.cs:27`, `Units/Unit.cs:45`, `Buildings/Tower.cs:30`,
`Tests/EditMode/Fakes/FakeTarget.cs`, `Tests/EditMode/TargetSelectorTests.cs`.

**Як перевірити.** Новий тест `FindBest_LowestHp_PicksWeakestInSight` зелений; усі старі `TargetSelectorTests` зелені (за замовчуванням `Nearest` — поведінка не змінилась).
У `Archer.asset` поставити `priority` = LowestHp → Play: лучники переводять вогонь на пораненого.

<details>
<summary>Розв'язок (перевірено: компілюється, усі EditMode-тести зелені, новий тест зелений)</summary>

1. Новий файл `Assets/_Game/Scripts/Core/TargetPriority.cs` (з шапкою-коментарем):
   ```csharp
   namespace ArcaneTowers.Core
   {
       public enum TargetPriority
       {
           Nearest,
           LowestHp
       }
   }
   ```
2. `ITargetable.cs` — після `bool IsAlive { get; }`:
   ```csharp
   float HpFraction { get; }   // 0..1 — для пріоритету LowestHp
   ```
3. `Unit.cs` і `Tower.cs` — після `IsAlive`:
   ```csharp
   public float HpFraction => _health != null ? _health.Fraction : 0f;
   ```
   `FakeTarget.cs` (тести): `public float HpFraction { get; set; } = 1f;`
4. `UnitData.cs` — після `targets`: `public TargetPriority priority;    // Nearest (§Р5) або LowestHp`
5. `TargetSelector.cs` — новий необов'язковий параметр і гілка:
   ```csharp
   public static ITargetable FindBest(Vector2 from, Team selfTeam, TargetMask mask, float sightRange, IReadOnlyList<ITargetable> candidates,
       TargetPriority priority = TargetPriority.Nearest)
   ...
   if (best == null || IsBetter(distance, t, bestDistance, best, priority))
   ...
   private static bool IsBetter(float distance, ITargetable t, float bestDistance, ITargetable best, TargetPriority priority)
   {
       if (priority == TargetPriority.LowestHp && !Mathf.Approximately(t.HpFraction, best.HpFraction))
       {
           return t.HpFraction < best.HpFraction;   // слабша ціль важливіша за ближчу
       }
       // далі — як було: рівна відстань → менший InstanceId, інакше ближчий
   ```
6. `UnitCombat.cs:45` — передати пріоритет: `TargetSelector.FindBest(pos, _team, _data.targets, _data.sightRange, UnitRegistry.All, _data.priority);`
   (Башта лишається з `Nearest` — її виклик `Tower.cs:82` не змінюється.)
7. Тест у `TargetSelectorTests.cs`:
   ```csharp
   [Test]
   public void FindBest_LowestHp_PicksWeakestInSight()
   {
       FakeTarget nearHealthy = Enemy(1, 1f, 0f);
       FakeTarget farWounded = Enemy(2, 4f, 0f);
       farWounded.HpFraction = 0.3f;
       var list = new List<ITargetable> { nearHealthy, farWounded };
       Assert.AreSame(nearHealthy, TargetSelector.FindBest(From, Team.Player, TargetMask.Ground, Sight, list));
       Assert.AreSame(farWounded, TargetSelector.FindBest(From, Team.Player, TargetMask.Ground, Sight, list, TargetPriority.LowestHp));
   }
   ```
8. `Archer.asset` → `priority` = LowestHp (і в `DefaultDataCreator`, щоб не перезаписалось).

Чому так: правило лишилось у **чистій** функції `TargetSelector`, вибір — у **даних** (`UnitData.priority`), а параметр за замовчуванням `Nearest` не ламає жодного старого виклику й тесту.
Пояснення на захисті: «у `IsBetter` спершу порівнюю HP, якщо пріоритет LowestHp; за рівного HP — старе правило відстані й `InstanceId`».

</details>

---

## Вправа 4. Знайти баг

**Умова.** На гілці `defense/bug-hunt` у коді три невеликі помилки. Знайти, виправити, переконатися, що тести зелені (червоних тестів 5: правило черги колоди перевіряють три тести).

**Як почати.**
```
git checkout defense/bug-hunt
```
Unity перекомпілює проєкт → Window → General → Test Runner → EditMode → Run All → 5 червоних тестів. Опис симптомів — `docs/defense/bug-hunt.md` на тій гілці.
Після тренування: `git checkout -- . && git checkout main` (гілку **не мержити**).

**Підказка.** Читай повідомлення тесту (`Expected … But was …`) і назву тесту — вона каже, яке правило порушено. Тоді шукай клас, що відповідає за це правило
(таблиця «правило GDD → клас → тест» у `02-economy-rules.md`).

**Розв'язки** — у `docs/defense/bug-hunt-solutions.md` (на `main`, під спойлерами). Не відкривай, поки не спробуєш.
