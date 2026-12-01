// ============================================================
// Клас: SpellCaster
// Відповідальність: застосовує заклинання обох сторін: Cast ставить у чергу з затримкою (або спрацьовує одразу при delay ≤ 0), Tick відлічує час,
//   на спрацюванні Damage б'є ворогів (спорудам × buildingDamageMultiplier), Heal лікує свої юніти через ITargetable.Heal. Без friendly fire.
// Хто викликає / від чого залежить: CardPlayService (гравець) і AIController → Cast; BattleLoop → Tick; ArenaInstaller.Start → Init. Живе на Systems,
//   доступний через ArenaContext.Spells. Кидає GameEvents.SpellCast (одразу) і SpellResolved (на спрацюванні). SpellTests.
// Ключові правила GDD: §Р6 — Вогняна куля 350, радіус 2,5, спорудам ×0,4, затримка 0,6; Лікування +350 своїм юнітам, радіус 3,0, миттєво.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Cards
{
    public class SpellCaster : MonoBehaviour, ITickable
    {
        private readonly List<PendingSpell> _pending = new List<PendingSpell>();
        private BattleLoop _loop;

        /// <summary>Скільки заклинань чекає затримки (тести, налагодження).</summary>
        public int PendingCount => _pending.Count;

        /// <summary>Реєструється в циклі бою.</summary>
        public void Init(BattleLoop loop)
        {
            _loop = loop;
            _loop.Register(this);
        }

        /// <summary>Кидає SpellCast одразу; при delay ≤ 0 спрацьовує миттєво, інакше чекає delay секунд у Tick.</summary>
        public void Cast(SpellData spell, Team caster, Vector2 point)
        {
            GameEvents.RaiseSpellCast(spell, caster, point);
            if (spell.delay <= 0f)
            {
                Resolve(spell, caster, point);
                return;
            }
            _pending.Add(new PendingSpell(spell, caster, point));
        }

        /// <summary>Відлічує затримки; ті, що дійшли до 0, спрацьовують і зникають зі списку.</summary>
        public void Tick(float dt)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)   // з кінця, бо видаляємо під час проходу
            {
                PendingSpell p = _pending[i];
                p.TimeLeft -= dt;
                if (p.TimeLeft > 0f)
                {
                    continue;
                }
                _pending.RemoveAt(i);
                Resolve(p.Spell, p.Caster, p.Point);
            }
        }

        private static void Resolve(SpellData spell, Team caster, Vector2 point)
        {
            int hits = spell.effect == SpellEffect.Damage ? ApplyDamage(spell, caster, point) : ApplyHeal(spell, caster, point);
            GameEvents.RaiseSpellResolved(spell, caster, point, hits);
        }

        // Damage: усі вороги в радіусі — юніти й споруди; спорудам шкода × buildingDamageMultiplier. Список — копія, тому смерть цілі не ламає прохід.
        private static int ApplyDamage(SpellData spell, Team caster, Vector2 point)
        {
            List<ITargetable> targets = SpellArea.CollectInRadius(point, spell.radius, TeamUtil.Opposite(caster), true, UnitRegistry.All);
            foreach (ITargetable t in targets)
            {
                float amount = t.Kind == TargetKind.Building ? spell.damage * spell.buildingDamageMultiplier : spell.damage;
                t.TakeDamage(amount);
            }
            return targets.Count;
        }

        // Heal: лише свої юніти (споруди не лікуються); Health сам не перевищує Max.
        private static int ApplyHeal(SpellData spell, Team caster, Vector2 point)
        {
            List<ITargetable> targets = SpellArea.CollectInRadius(point, spell.radius, caster, false, UnitRegistry.All);
            foreach (ITargetable t in targets)
            {
                t.Heal(spell.heal);
            }
            return targets.Count;
        }
    }
}
