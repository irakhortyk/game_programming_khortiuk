// ============================================================
// Клас: GameEvents
// Відповідальність: статична «дошка» глобальних подій бою: атака, знищення башти, поява/смерть юніта, старт/кінець матчу, заклинання, розіграш карти. Логіка кидає Raise*, представлення підписується.
// Хто викликає / від чого залежить: Tower (RaiseAttack, RaiseTowerDestroyed), пізніше Unit/UnitSpawner (RaiseUnitSpawned/RaiseUnitDied);
//   GameManager (RaiseMatchStarted/RaiseMatchEnded), SpellCaster (RaiseSpellCast/RaiseSpellResolved), CardPlayService (RaiseCardPlayed); слухають UI, звук, VFX. ClearAll — перед новим матчем і в тестах (статичні підписки переживають сцену).
// Ключові правила GDD: §Р3 — дозволений статичний синглтон; логіка не знає про UI/звук/VFX.
// ============================================================
using System;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public static class GameEvents
    {
        /// <summary>Хтось ударив: (атакувальник, ціль). Шкода вже нанесена.</summary>
        public static event Action<object, ITargetable> AttackPerformed;

        /// <summary>Снаряд влучив: (точка влучання, ціль). Шкода вже нанесена (E4-T7, для VFX).</summary>
        public static event Action<Vector2, ITargetable> ProjectileHit;

        /// <summary>Башту або фортецю знищено.</summary>
        public static event Action<Tower> TowerDestroyed;

        /// <summary>Юніт з'явився на арені (тип ITargetable, бо класу Unit ще нема — E1-T6).</summary>
        public static event Action<ITargetable> UnitSpawned;

        /// <summary>Юніт загинув.</summary>
        public static event Action<ITargetable> UnitDied;

        /// <summary>Почалась остання хвилина (Elapsed ≥ MatchRulesData.doubleRateAt) — один раз за матч; музика перемикається (E5-T3).</summary>
        public static event Action FinalMinuteStarted;

        /// <summary>Матч почався (GameManager.StartMatch).</summary>
        public static event Action MatchStarted;

        /// <summary>Матч завершено з результатом (GameManager, один раз).</summary>
        public static event Action<MatchOutcome> MatchEnded;

        /// <summary>Заклинання застосовано в точці; спрацює через SpellData.delay.</summary>
        public static event Action<SpellData, Team, Vector2> SpellCast;

        /// <summary>Заклинання спрацювало; останній аргумент — скільки цілей зачепило.</summary>
        public static event Action<SpellData, Team, Vector2, int> SpellResolved;

        /// <summary>Карту зіграно (енергію списано, спавн/заклинання вже виконано).</summary>
        public static event Action<Team, CardData, Vector2> CardPlayed;

        public static void RaiseAttack(object attacker, ITargetable target)
        {
            AttackPerformed?.Invoke(attacker, target);
        }

        public static void RaiseProjectileHit(Vector2 point, ITargetable target)
        {
            ProjectileHit?.Invoke(point, target);
        }

        public static void RaiseTowerDestroyed(Tower tower)
        {
            TowerDestroyed?.Invoke(tower);
        }

        public static void RaiseUnitSpawned(ITargetable unit)
        {
            UnitSpawned?.Invoke(unit);
        }

        public static void RaiseUnitDied(ITargetable unit)
        {
            UnitDied?.Invoke(unit);
        }

        public static void RaiseMatchStarted()
        {
            MatchStarted?.Invoke();
        }

        public static void RaiseFinalMinuteStarted()
        {
            FinalMinuteStarted?.Invoke();
        }

        public static void RaiseMatchEnded(MatchOutcome outcome)
        {
            MatchEnded?.Invoke(outcome);
        }

        public static void RaiseSpellCast(SpellData spell, Team caster, Vector2 point)
        {
            SpellCast?.Invoke(spell, caster, point);
        }

        public static void RaiseSpellResolved(SpellData spell, Team caster, Vector2 point, int hits)
        {
            SpellResolved?.Invoke(spell, caster, point, hits);
        }

        public static void RaiseCardPlayed(Team team, CardData card, Vector2 point)
        {
            CardPlayed?.Invoke(team, card, point);
        }

        /// <summary>Скидає всі підписки — перед новим матчем і в тестах.</summary>
        public static void ClearAll()
        {
            AttackPerformed = null;
            ProjectileHit = null;
            TowerDestroyed = null;
            UnitSpawned = null;
            UnitDied = null;
            MatchStarted = null;
            FinalMinuteStarted = null;
            MatchEnded = null;
            SpellCast = null;
            SpellResolved = null;
            CardPlayed = null;
        }
    }
}
