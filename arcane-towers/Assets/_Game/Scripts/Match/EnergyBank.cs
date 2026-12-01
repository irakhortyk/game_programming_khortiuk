// ============================================================
// Клас: EnergyBank
// Відповідальність: запас енергії однієї сторони: плавне нарахування за dt з двома швидкостями (до/після doubleRateAt), clamp до максимуму,
//   перевірка й списання вартості карт, подія Changed. Чистий клас без Unity-об'єктів.
// Хто викликає / від чого залежить: GameManager/EnergySystem тікають Tick(dt, elapsed) для гравця і ШІ; CardPlayService і ШІ — CanAfford/TrySpend;
//   HUD підписується на Changed. Усі цифри — з MatchRulesData. EnergyBankTests.
// Ключові правила GDD: max 10, старт 5, 0,5/с перші 180 с, далі 1,0/с; понад максимум не накопичується; карту не зіграти без енергії.
// ============================================================
using System;
using UnityEngine;

namespace ArcaneTowers.Match
{
    public class EnergyBank
    {
        private readonly float _max;
        private float _wasted;   // сума регенерації, що вперлась у стелю
        private readonly float _rateNormal;     // одиниць/с до _doubleRateAt
        private readonly float _rateFast;       // одиниць/с після
        private readonly float _doubleRateAt;   // секунда матчу, з якої швидкість подвоюється
        private float _current;

        /// <summary>Поточна енергія (float — для плавної смуги в HUD).</summary>
        public float Current => _current;

        /// <summary>Ціла частина — стільки «одиниць» видно гравцеві.</summary>
        public int Whole => (int)_current;

        public float Max => _max;

        /// <summary>Після кожної зміни: нове значення Current.</summary>
        public event Action<float> Changed;

        public EnergyBank(float start, float max, float rateNormal, float rateFast, float doubleRateAt)
        {
            _max = max;
            _rateNormal = rateNormal;
            _rateFast = rateFast;
            _doubleRateAt = doubleRateAt;
            _current = Mathf.Clamp(start, 0f, max);
        }

        public EnergyBank(MatchRulesData rules)
            : this(rules.energyStart, rules.energyMax, rules.energyRateNormal, rules.energyRateFast, rules.doubleRateAt)
        {
        }

        /// <summary>Нарахування за крок. elapsedMatchTime — секунд від старту матчу на початку кроку. Крок, що перетинає doubleRateAt, ділиться на дві частини.</summary>
        public void Tick(float dt, float elapsedMatchTime)
        {
            if (dt <= 0f)
            {
                return;
            }
            float end = elapsedMatchTime + dt;
            float gained;
            if (end <= _doubleRateAt)
            {
                gained = dt * _rateNormal;
            }
            else if (elapsedMatchTime >= _doubleRateAt)
            {
                gained = dt * _rateFast;
            }
            else
            {
                float before = _doubleRateAt - elapsedMatchTime;          // частина кроку до межі
                gained = before * _rateNormal + (dt - before) * _rateFast;
            }
            float room = _max - _current;
            if (gained > room)
            {
                _wasted += gained - room;                                  // «згоріло» на стелі — метрика для балансу (E6-T1)
            }
            Set(_current + gained);
        }

        /// <summary>Скільки енергії не нараховано через стелю max за матч (симулятор, звіт балансу).</summary>
        public float Wasted => _wasted;

        /// <summary>Чи вистачає енергії на карту вартістю cost.</summary>
        public bool CanAfford(int cost)
        {
            return _current >= cost;
        }

        /// <summary>Списує cost, якщо вистачає. Інакше false і нічого не змінює.</summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0 || !CanAfford(cost))
            {
                return false;
            }
            Set(_current - cost);
            return true;
        }

        private void Set(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, _max);
            if (Mathf.Approximately(clamped, _current))
            {
                return;
            }
            _current = clamped;
            Changed?.Invoke(_current);
        }
    }
}
