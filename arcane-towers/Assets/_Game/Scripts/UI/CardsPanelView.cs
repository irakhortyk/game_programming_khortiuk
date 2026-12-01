// ============================================================
// Клас: CardsPanelView
// Відповідальність: сторінка «Карти» в меню: показує всі карти гри (іконка, назва, ціна, характеристики з CardInfoText). Комірок стільки,
//   скільки карт у Data/Cards на момент побудови сцени; тексти заповнюються під час показу з CardData — зміна чисел балансу в .asset одразу
//   видна на сторінці. Лише показ: нічого не рахує й не змінює.
// Хто викликає / від чого залежить: CardsPanelBuilder (Editor) → Setup; StartPanelView.Bind → Bind (кнопки «Карти» й «Назад»). CardData.
// Ключові правила GDD: §5–§6 — карти й характеристики; зручність: гравець бачить, що робить кожна карта.
// ============================================================
using ArcaneTowers.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class CardsPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Button _close;
        [SerializeField] private CardData[] _cards;      // усі карти гри, порядок комірок
        [SerializeField] private Image[] _icons;
        [SerializeField] private TMP_Text[] _names;
        [SerializeField] private TMP_Text[] _costs;
        [SerializeField] private TMP_Text[] _stats;

        public bool IsShown => _root.activeSelf;
        public Button CloseButton => _close;
        public int Count => _cards.Length;

        /// <summary>Текст характеристик комірки (тести, eval).</summary>
        public string StatsText(int index) => _stats[index].text;

        /// <summary>Editor (CardsPanelBuilder): посилання; панель схована.</summary>
        public void Setup(GameObject root, Button close, CardData[] cards, Image[] icons, TMP_Text[] names, TMP_Text[] costs, TMP_Text[] stats)
        {
            _root = root;
            _close = close;
            _cards = cards;
            _icons = icons;
            _names = names;
            _costs = costs;
            _stats = stats;
            Hide();
        }

        /// <summary>Підписує кнопку «Назад» (у рантаймі).</summary>
        public void Bind()
        {
            _close.onClick.AddListener(Hide);
        }

        /// <summary>Заповнює комірки з даних карт і показує сторінку.</summary>
        public void Show()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                CardData card = _cards[i];
                _icons[i].sprite = card.icon;
                _icons[i].enabled = card.icon != null;
                _names[i].text = card.displayName;
                _costs[i].text = card.cost.ToString();
                _stats[i].text = CardInfoText.Describe(card);
            }
            _root.SetActive(true);
        }

        public void Hide()
        {
            _root.SetActive(false);
        }
    }
}
