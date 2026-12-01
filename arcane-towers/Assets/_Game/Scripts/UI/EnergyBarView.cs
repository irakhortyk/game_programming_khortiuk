// ============================================================
// Клас: EnergyBarView
// Відповідальність: смуга енергії гравця: заповнення плавно наздоганяє поточне значення (≈ 0,2 с), ціле число в «краплі»; на максимумі число
//   пульсує — підказка, що енергія марнується. Лише показ.
// Хто викликає / від чого залежить: HudBuilder → Setup; UIManager → Show(current, max) на EnergyBank.Changed. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §4 — енергія 0..10.
// ============================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class EnergyBarView : MonoBehaviour
    {
        private const float Smoothing = 15f;            // 1/с: за 0,2 с проходить ≈ 95 % різниці
        private const float FullPulse = 0.08f;          // ±8 % масштабу числа на максимумі
        private const float PulseSpeed = 6f;

        [SerializeField] private Image _fill;            // Image.Type.Filled, Horizontal
        [SerializeField] private TMP_Text _number;

        private float _target;
        private bool _full;

        /// <summary>Поточне показане заповнення (анімоване).</summary>
        public float Fill => _fill.fillAmount;

        public void Setup(Image fill, TMP_Text number)
        {
            _fill = fill;
            _number = number;
        }

        public void Show(float current, float max)
        {
            _target = max > 0f ? current / max : 0f;
            _full = max > 0f && current >= max;
            _number.text = ((int)current).ToString();
        }

        private void LateUpdate()
        {
            _fill.fillAmount = Mathf.Lerp(_fill.fillAmount, _target, 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime));
            float scale = _full ? 1f + FullPulse * Mathf.Sin(Time.unscaledTime * PulseSpeed) : 1f;
            _number.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
