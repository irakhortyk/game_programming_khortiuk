// ============================================================
// Клас: TimerView
// Відповідальність: показує час до кінця матчу «m:ss»; в останню хвилину (подвійна енергія) додає «×2» і змінює вигляд. Лише візуал.
//   E8-T7: червоний текст на жовтій стрічці мав контраст ≈ 2,3:1 → в останню хвилину стрічка стає червоною, текст світлим з обведенням,
//   стрічка «б'ється» раз на секунду (FeelSettings, unscaled). Без стрічки (тести) — лише колір тексту.
// Хто викликає / від чого залежить: UIManager.LateUpdate → Show(timeLeft, doubleRate); HudBuilder → Setup(TMP_Text), SetupRibbon. TimerViewTests.
// Ключові правила GDD: матч 4:00; зі 180-ї с енергія ×2.
// ============================================================
using ArcaneTowers.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class TimerView : MonoBehaviour
    {
        private const string DoubleRateSuffix = "  ×2";   // E4-T9: без слова «енергія» — не влазило на стрічку
        private static readonly Color NormalColor = GamePalette.TextDark;       // темно-коричневий на жовтій стрічці (E4-T8; з E8-T3 — з палітри)
        private static readonly Color LastMinuteColor = GamePalette.TextLight;   // E8-T7: світлий на червоній стрічці (було Damage на жовтій)

        [SerializeField] private TMP_Text _text;
        [SerializeField] private Image _ribbon;          // E8-T7: стрічка під таймером; може бути null
        [SerializeField] private Sprite _normalRibbon;
        [SerializeField] private Sprite _lastMinuteRibbon;
        [SerializeField] private FeelSettings _feel;      // пульс останньої хвилини; може бути null

        /// <summary>Поточний напис (тести, eval).</summary>
        public string Text => _text.text;

        public void Setup(TMP_Text text)
        {
            _text = text;
        }

        /// <summary>E8-T7: стрічка, що в останню хвилину змінює спрайт normal → lastMinute і пульсує.</summary>
        public void SetupRibbon(Image ribbon, Sprite normal, Sprite lastMinute, FeelSettings feel)
        {
            _ribbon = ribbon;
            _normalRibbon = normal;
            _lastMinuteRibbon = lastMinute;
            _feel = feel;
        }

        /// <summary>«4:00», «3:59», «0:00»: ціла частина секунд вниз, від'ємне — нуль.</summary>
        public static string Format(float timeLeft)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(timeLeft));
            return total / 60 + ":" + (total % 60).ToString("00");
        }

        public void Show(float timeLeft, bool doubleRate)
        {
            _text.text = doubleRate ? Format(timeLeft) + DoubleRateSuffix : Format(timeLeft);
            _text.color = doubleRate ? LastMinuteColor : NormalColor;
            if (_ribbon == null) return;
            _ribbon.sprite = doubleRate ? _lastMinuteRibbon : _normalRibbon;
            bool pulse = doubleRate && timeLeft > 0f && _feel != null;
            float s = pulse ? 1f + _feel.timerPulseAmplitude * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * _feel.timerPulseSpeed)) : 1f;
            _ribbon.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
