# Підготовка до захисту

Матеріали для репетицій (етап 7). Кожен файл: пояснення класів простими словами, «що станеться, якщо…», ключові рядки (`файл:рядок`),
ймовірні питання викладача зі зразковими відповідями, квіз із відповідями під спойлером.
Номери рядків звірені з кодом скриптом (кожне посилання `Файл.cs:N` друкує відповідний рядок) — після змін у коді перевірити знову.

| Файл | Тема | Тікет |
|---|---|---|
| [01-battle-core.md](01-battle-core.md) | Ядро бою: Health, UnitRegistry, TargetSelector, Unit, UnitMovement, UnitCombat, Projectile, Tower, BattleLoop, UnitFactory; трасування тіку Воїна; квіз 15 | E7-T2 |
| [02-economy-rules.md](02-economy-rules.md) | Економіка, правила, заклинання: EnergyBank, Deck, CardData/DeckData, CardPlayService, DeployRules, PlayerInputController, SpellCaster, SpellArea, MatchRules, GameManager, MatchSettings; таблиця «правило GDD → клас → тест»; квіз 15 | E7-T3 |
| [03-ai-presentation.md](03-ai-presentation.md) | ШІ (AIContext, ThreatEvaluator, LaneAnalysis, ClusterFinder, RandomBrain, ScoreBrain/ScoreHeuristics, AIProfile, AIController); 4 реальні рішення ScoreBrain з усіма кандидатами (`AgentScripts/AIDecisionProbe.cs`); складність = дані (3 профілі); логіка vs представлення, симуляція без графіки; editor-білдери; квіз 15 + 3 на розуміння | E7-T4 |
| [04-add-card.md](04-add-card.md) | Нова карта без коду: перевірка «Списником» (E7-T5), що «зашито» (тест на 6 карт, tint у префабі), покрокова інструкція через Inspector | E7-T5 |
| [05-exercises.md](05-exercises.md) | 4 вправи захисту: параметр (Голем +20 %), карта «Велетень-лучник», правило цілі LowestHp (розв'язок перевірено: 247/247), пошук бага | E7-T6 |
| [bug-hunt-solutions.md](bug-hunt-solutions.md) | Розв'язки трьох помилок гілки `defense/bug-hunt` (не мержити; симптоми — `docs/defense/bug-hunt.md` на гілці) | E7-T6 |
