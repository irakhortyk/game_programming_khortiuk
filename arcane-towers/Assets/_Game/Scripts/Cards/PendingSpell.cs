// ============================================================
// Клас: PendingSpell
// Відповідальність: заклинання, що чекає затримки: дані, команда, точка і залишок часу. Лише дані — без GameObject-а (візуал додасться в E4).
// Хто викликає / від чого залежить: SpellCaster створює в Cast і зменшує TimeLeft у Tick.
// Ключові правила GDD: §Р6 — Вогняна куля спрацьовує через 0,6 с після кліку.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Cards
{
    public class PendingSpell
    {
        public readonly SpellData Spell;
        public readonly Team Caster;
        public readonly Vector2 Point;
        public float TimeLeft;   // секунд до спрацювання

        public PendingSpell(SpellData spell, Team caster, Vector2 point)
        {
            Spell = spell;
            Caster = caster;
            Point = point;
            TimeLeft = spell.delay;
        }
    }
}
