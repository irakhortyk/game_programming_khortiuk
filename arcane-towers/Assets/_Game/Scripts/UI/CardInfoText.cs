// ============================================================
// Клас: CardInfoText
// Відповідальність: чиста функція «карта → текст характеристик» для сторінки «Карти»: для війська — тип (наземний / літає), HP, шкода й
//   інтервал удару, дальність, швидкість, кого б'є, кількість юнітів; для заклинання — шкода (і множник по спорудах) або лікування, радіус,
//   затримка. Усі числа — з CardData / UnitData / SpellData, у коді чисел балансу нема.
// Хто викликає / від чого залежить: CardsPanelView.Show; тести CardInfoTextTests. CardData, UnitData, SpellData, TargetMask.
// Ключові правила GDD: §5–§6 — характеристики карт; нова карта з'являється на сторінці без правки коду.
// ============================================================
using System.Globalization;
using System.Text;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;

namespace ArcaneTowers.UI
{
    public static class CardInfoText
    {
        /// <summary>Рядки характеристик карти (розділені '\n').</summary>
        public static string Describe(CardData card)
        {
            var sb = new StringBuilder();
            if (card.kind == CardKind.Troop && card.unit != null) Troop(sb, card);
            else if (card.spell != null) Spell(sb, card.spell);
            return sb.ToString().TrimEnd('\n');
        }

        private static void Troop(StringBuilder sb, CardData card)
        {
            UnitData u = card.unit;
            sb.Append(u.kind == TargetKind.Air ? "Літає" : "Наземний");
            if (card.spawnCount > 1) sb.Append(" ×").Append(card.spawnCount);
            sb.Append('\n');
            sb.Append("HP: ").Append(Num(u.maxHp)).Append('\n');
            sb.Append("Шкода: ").Append(Num(u.damage)).Append(" / ").Append(Num(u.attackInterval)).Append(" с\n");
            sb.Append("Дальність: ").Append(Num(u.attackRange)).Append('\n');
            sb.Append("Швидкість: ").Append(Num(u.moveSpeed)).Append('\n');
            sb.Append("Б'є: ").Append(Targets(u.targets)).Append('\n');
        }

        private static void Spell(StringBuilder sb, SpellData s)
        {
            sb.Append("Заклинання\n");
            if (s.effect == SpellEffect.Damage)
            {
                sb.Append("Шкода: ").Append(Num(s.damage)).Append('\n');
                sb.Append("Спорудам: ×").Append(Num(s.buildingDamageMultiplier)).Append('\n');
            }
            else
            {
                sb.Append("Лікує: ").Append(Num(s.heal)).Append('\n');
            }
            sb.Append("Радіус: ").Append(Num(s.radius)).Append('\n');
            sb.Append("Затримка: ").Append(Num(s.delay)).Append(" с\n");
        }

        /// <summary>Перелік цілей маски словами: «землю, повітря, споруди».</summary>
        public static string Targets(TargetMask mask)
        {
            var sb = new StringBuilder();
            Add(sb, mask, TargetMask.Ground, "землю");
            Add(sb, mask, TargetMask.Air, "повітря");
            Add(sb, mask, TargetMask.Building, "споруди");
            return sb.Length == 0 ? "нічого" : sb.ToString();
        }

        private static void Add(StringBuilder sb, TargetMask mask, TargetMask flag, string word)
        {
            if ((mask & flag) == 0) return;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(word);
        }

        // Число без зайвих нулів, з десятковою комою: 1.6 → «1,6», 550 → «550».
        private static string Num(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}
