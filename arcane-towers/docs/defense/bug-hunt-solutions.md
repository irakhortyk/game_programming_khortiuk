# Розв'язки пошуку бага (E7-T6)

Гілка `defense/bug-hunt` — три помилки, 5 червоних EditMode-тестів. Спершу спробуй сам (`docs/defense/bug-hunt.md` на тій гілці), потім відкривай.
Перевірка: після всіх трьох виправлень — 246 / 246 зелених. Гілку не мержити; `git diff main defense/bug-hunt -- Assets` показує всі три помилки одразу (це «підглядання»).

<details>
<summary>Баг 1 — енергія більша за 10 (`EdgeCaseTests.Energy_9_9_Plus0_5_Is10_Not10_4`)</summary>

**Де:** `Assets/_Game/Scripts/Match/EnergyBank.cs`, метод `Set` і початок `Tick`.

**Що зламано:** замість `Mathf.Clamp(value, 0f, _max)` стоїть
```csharp
float clamped = value > _max + CapTolerance ? _max : Mathf.Max(value, 0f);   // CapTolerance = 0.5f — «допуск на похибку float»
```
і в `Tick` додано ранній вихід `|| _current >= _max`. Великий перелив (5 → 35) обрізається, а малий (9,9 + 0,5 = 10,4) — ні; поки енергії ≥ 10, вона більше не росте,
тож 10,4 «застрягає». Тест `Tick_60s` проходить (крок 0,25 дає рівно 10), тому помилку видно лише на граничному випадку — для цього і є `EdgeCaseTests`.

**Виправлення:** повернути `float clamped = Mathf.Clamp(value, 0f, _max);`, прибрати `CapTolerance` і `|| _current >= _max` з першої умови `Tick`.
Мораль: «допуск» на межі правила гри — це вже інше правило; стелю енергії тримає один `Clamp`.

</details>

<details>
<summary>Баг 2 — зіграна карта йде на початок черги (3 тести `DeckTests`)</summary>

**Де:** `Assets/_Game/Scripts/Cards/Deck.cs`, метод `Play`.

**Що зламано:** після `_hand[handIndex] = _queue.Dequeue();` черга перебудовується так, що зіграна карта стає **першою**:
```csharp
CardData[] rest = _queue.ToArray();
_queue.Clear();
_queue.Enqueue(played);
foreach (CardData c in rest) _queue.Enqueue(c);
```
Тому наступний розіграш одразу повертає її в руку, а одна з карт черги «застрягає» (тест `SixPlays…`: зіграно 5 різних карт замість 6).

**Виправлення:** рівно один рядок, як у GDD §5 — `_queue.Enqueue(played);` (кінець черги). Перебудову черги прибрати.
Мораль: `Queue<T>` — FIFO; «вставити на початок» вимагає хитрощів — це сигнал, що правило порушено.

</details>

<details>
<summary>Баг 3 — Воїн б'є Дрона (`UnitCombatTests.Warrior_IgnoresAirTarget`)</summary>

**Де:** `Assets/_Game/Scripts/Units/UnitCombat.cs`, рядок пошуку цілі в `Evaluate`.

**Що зламано:**
```csharp
_target = TargetSelector.FindBest(pos, _team, _data.targets | TargetMask.Air, _data.sightRange, UnitRegistry.All);
```
`| TargetMask.Air` додає біт «повітря» до маски **кожного** юніта, тож Воїн і навіть Голем бачать Дрона як ціль. У даних (`Warrior.asset`, маска Ground | Building) усе правильно —
тому тести даних (`UnitDataValidationTests`) зелені, а червоний лише тест поведінки.

**Виправлення:** передавати маску з даних без змін — `_data.targets`.
Мораль: правило «хто кого б'є» живе в даних (`UnitData.targets`) і в чистій `TargetMaskUtil.Allows`; код не має його «підправляти».

</details>
