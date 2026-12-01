// ============================================================
// Клас: Health
// Відповідальність: спільне здоров'я юніта або споруди: Init, TakeDamage, Heal, стан IsAlive; кидає події Damaged/Healed/Died.
// Хто викликає / від чого залежить: власники Unit і Tower викликають Init/TakeDamage/Heal; UI, звук і VFX лише підписуються на події.
//   Health не знає про UI/звук і НЕ викликає Destroy — знищення об'єкта робить власник за подією Died.
// Ключові правила GDD: §Р6 — maxHp береться з UnitData/TowerData; смерть, коли HP впало до 0; Died кидається рівно один раз.
// ============================================================
using System;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public class Health : MonoBehaviour
    {
        private float _current;
        private float _max;

        /// <summary>Поточне HP: 0 ≤ Current ≤ Max.</summary>
        public float Current => _current;

        /// <summary>Максимальне HP, задане в Init.</summary>
        public float Max => _max;

        /// <summary>Живий, доки Current більше 0.</summary>
        public bool IsAlive => _current > 0f;

        /// <summary>Частка HP від 0 до 1 (для HP-барів у майбутніх тікетах).</summary>
        public float Fraction => _max > 0f ? _current / _max : 0f;

        /// <summary>Після урону: (health, фактично знятий урон — не більше, ніж було HP).</summary>
        public event Action<Health, float> Damaged;

        /// <summary>Після лікування: (health, фактично відновлене HP — не більше, ніж бракувало до Max).</summary>
        public event Action<Health, float> Healed;

        /// <summary>Рівно один раз, коли HP впало до 0.</summary>
        public event Action<Health> Died;

        /// <summary>Задає максимум і заповнює HP до повного.</summary>
        public void Init(float maxHp)
        {
            _max = maxHp;
            _current = maxHp;
        }

        /// <summary>Знімає HP. Ігнорує amount ≤ 0 і удари по мертвому. Коли HP впало до 0 — кидає Died (один раз, бо мертвий далі ігнорується).</summary>
        public void TakeDamage(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }
            float applied = Mathf.Min(amount, _current);   // overkill не опускає HP нижче 0
            _current -= applied;
            Damaged?.Invoke(this, applied);
            if (_current <= 0f)
            {
                Died?.Invoke(this);
            }
        }

        /// <summary>Відновлює HP лише живому і не вище Max. Ігнорує amount ≤ 0; якщо HP уже повне — подія не кидається.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }
            float applied = Mathf.Min(amount, _max - _current);
            if (applied <= 0f)
            {
                return;
            }
            _current += applied;
            Healed?.Invoke(this, applied);
        }
    }
}
