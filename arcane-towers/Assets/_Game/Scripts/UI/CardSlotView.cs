// ============================================================
// Клас: CardSlotView
// Відповідальність: картка в руці (або «наступна»): показує іконку, назву, ціну; коли бракує енергії — сіра іконка й затемнення зверху на частку,
//   якої ще бракує (заповнюється з ростом енергії); вибрана — золота рамка й підйом; під курсором — збільшення 1,05; доступна — легка пульсація.
//   Кнопка → onClick(index). Нічого не рахує. E8-T7: недоступна — сіра іконка CardData.iconDisabled і приглушена крапля ціни.
// Хто викликає / від чого залежить: HudBuilder/CardSlotBuilder → Setup; UIManager → Bind(onClick), Show(card, affordable, selected, progress).
//   CardData (icon, displayName, cost). LateUpdate — дозволений виняток для view-класів (анімація за unscaled time). Наведення — IPointerEnter/Exit uGUI.
// Ключові правила GDD: §10 — 4 карти з ціною; картка без енергії затемнена.
// ============================================================
using System;
using ArcaneTowers.Cards;
using ArcaneTowers.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class CardSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float PulseAmplitude = 0.02f;   // ±2 % масштабу
        private const float PulseSpeed = 4f;          // рад/с
        private const float HoverScale = 1.05f;
        private const float SelectedLift = 10f;       // px UI (E8-T7: було 16 — рамка впиралась у верхній ряд)
        private const float Smoothing = 14f;          // швидкість наближення до цілі (1/с)
        private static readonly Color GreyIcon = new Color(0.55f, 0.55f, 0.55f, 1f);   // запасний варіант, якщо iconDisabled ще не згенеровано
        private static readonly Color CostMuted = Color.Lerp(GamePalette.Energy, GamePalette.Ink, 0.45f);   // E8-T7: ціна недоступної карти

        [SerializeField] private int _index;        // слот руки 0..3; −1 для «наступної»
        [SerializeField] private Button _button;    // null у NextCardView
        [SerializeField] private Image _dim;        // затемнення «скільки бракує» (Filled Vertical, origin Top)
        [SerializeField] private Image _frame;      // рамка вибору; null у NextCardView
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _cost;
        [SerializeField] private Image _icon;       // іконка карти (CardData.icon)
        [SerializeField] private Image _costDrop;   // E8-T7: «крапля» під ціною; може бути null
        [SerializeField] private FeelSettings _feel; // E8-T4: тремтіння при відмові; може бути null

        private bool _affordable;
        private bool _hover;
        private float _lift;
        private Vector2 _basePos;
        private bool _baseSaved;
        private float _reject;       // > 0 — картка тремтить після відмови (с)

        public int Index => _index;
        public Button Button => _button;
        public string Name => _name.text;
        public bool Dimmed => _dim.enabled;
        public bool Selected => _frame != null && _frame.enabled;

        public void Setup(int index, Button button, Image dim, Image frame, TMP_Text name, TMP_Text cost, Image icon = null, Image costDrop = null)
        {
            _costDrop = costDrop;
            _index = index;
            _button = button;
            _dim = dim;
            _frame = frame;
            _name = name;
            _cost = cost;
            _icon = icon;
        }

        public void SetupFeel(FeelSettings feel)
        {
            _feel = feel;
        }

        /// <summary>E8-T4: карту не зіграно (бракує енергії / не та зона) — картка тремтить по X, ціна на мить червона.</summary>
        public void Reject()
        {
            if (_feel != null)
            {
                _reject = _feel.rejectDuration;
            }
        }

        /// <summary>Підписує кнопку на onClick(index). Викликати в рантаймі (UIManager.Init).</summary>
        public void Bind(Action<int> onClick)
        {
            if (_button != null)
            {
                _button.onClick.AddListener(() => onClick(_index));
            }
        }

        /// <summary>progress — частка ціни, яку вже накопичено (0..1); при affordable ігнорується.</summary>
        public void Show(CardData card, bool affordable, bool selected, float progress = 1f)
        {
            _name.text = card.displayName;
            _name.color = affordable ? GamePalette.TextDark : GamePalette.TextLight;   // рецензія v1.2: темна назва на затемненні не читалась
            _cost.text = card.cost.ToString();
            _affordable = affordable;
            _dim.enabled = !affordable;
            _dim.fillAmount = 1f - Mathf.Clamp01(progress);
            if (_frame != null)
            {
                _frame.enabled = selected;
            }
            if (_costDrop != null)
            {
                _costDrop.color = affordable ? GamePalette.Energy : CostMuted;
            }
            if (_icon != null)
            {
                bool grey = !affordable && card.iconDisabled != null;
                _icon.sprite = grey ? card.iconDisabled : card.icon;
                _icon.enabled = card.icon != null;
                _icon.color = affordable || grey ? Color.white : GreyIcon;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = _button != null;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
        }

        // Плавно: підйом вибраної, збільшення під курсором, пульсація доступної. Час — unscaled (працює і при ×4, і на паузі логіки).
        private void LateUpdate()
        {
            var rt = (RectTransform)transform;
            if (!_baseSaved)
            {
                _basePos = rt.anchoredPosition;
                _baseSaved = true;
            }
            float k = 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime);
            _lift = Mathf.Lerp(_lift, Selected ? SelectedLift : 0f, k);
            float shake = 0f;
            if (_reject > 0f)
            {
                _reject -= Time.unscaledDeltaTime;
                shake = Mathf.Sin(_reject * _feel.rejectFrequency) * _feel.rejectAmplitude * Mathf.Clamp01(_reject / _feel.rejectDuration);
            }
            _cost.color = _reject > 0f ? _feel.invalidColor : GamePalette.TextLight;
            rt.anchoredPosition = _basePos + new Vector2(shake, _lift);
            bool pulse = _button != null && _affordable && !Selected && !_hover;
            float target = _hover ? HoverScale : (pulse ? 1f + PulseAmplitude * Mathf.Sin(Time.unscaledTime * PulseSpeed) : 1f);
            float scale = Mathf.Lerp(transform.localScale.x, target, k);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
