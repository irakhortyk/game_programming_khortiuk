// ============================================================
// Клас: UnitRegistry
// Відповідальність: статичний реєстр усіх цілей на арені (юніти й споруди) — джерело кандидатів для пошуку цілі без коллайдерів.
// Хто викликає / від чого залежить: Unit і Tower реєструються в Init і знімаються за подією Health.Died; бій бере Enemies(team)/All і передає
//   у TargetSelector.FindBest; перед новим матчем і в тестах — Clear(). Сам реєстр нічого не фільтрує за життям — це робить TargetSelector.
// Ключові правила GDD: §Р5 — кандидати для вибору цілі; CLAUDE.md — Physics2D для пошуку цілей заборонено, дозволений статичний синглтон.
// ============================================================
using System.Collections.Generic;

namespace ArcaneTowers.Core
{
    public static class UnitRegistry
    {
        private static readonly List<ITargetable> _all = new List<ITargetable>();
        private static int _nextId;   // лічильник InstanceId: менший id = створений раніше (§Р5, рівна відстань)

        /// <summary>Усі зареєстровані цілі (лише читання).</summary>
        public static IReadOnlyList<ITargetable> All => _all;

        /// <summary>Додає ціль. null і повторна реєстрація тієї самої цілі ігноруються.</summary>
        public static void Register(ITargetable target)
        {
            if (target == null || _all.Contains(target))
            {
                return;
            }
            _all.Add(target);
        }

        /// <summary>Знімає ціль із реєстру (власник робить це за подією Died).</summary>
        public static void Unregister(ITargetable target)
        {
            _all.Remove(target);
        }

        /// <summary>Очищає реєстр і скидає лічильник id: перед новим матчем і в тестах (статика переживає зміну сцени).</summary>
        public static void Clear()
        {
            _all.Clear();
            _nextId = 0;
        }

        /// <summary>Наступний унікальний InstanceId для нової цілі (1, 2, 3…). Детермінований — зручно для тестів.</summary>
        public static int NextInstanceId()
        {
            _nextId++;
            return _nextId;
        }

        /// <summary>Цілі протилежної сторони (живі й мертві — фільтрує TargetSelector). Ліниво, без LINQ.</summary>
        public static IEnumerable<ITargetable> Enemies(Team team)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Team != team)
                {
                    yield return _all[i];
                }
            }
        }
    }
}
