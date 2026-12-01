// ============================================================
// Клас: PlayerInputController
// Відповідальність: ввід гравця: вибрана карта (слот руки), ЛКМ по полю → світова точка → CardPlayService.TryPlay; ПКМ/Escape скасовують вибір;
//   клік по UI ігнорується. Показує зони розміщення через DeployZoneHighlighter, поки вибрано Troop-карту.
// Хто викликає / від чого залежить: Unity Update (дозволений виняток CLAUDE.md — це ввід, єдине місце читання Mouse/Keyboard); HUD → SelectCard;
//   ArenaInstaller.Start → Init(service, side); бутстрапер → Setup(camera, zones). Події SelectionChanged (HUD), PlayRejected (HUD/звук).
// Ключові правила GDD: §Р1 — новий Input System (Mouse.current, Keyboard.current), фільтр EventSystem.IsPointerOverGameObject; без UnityEngine.Input.
// ============================================================
using System;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArcaneTowers.UI
{
    public class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private Camera _camera;                 // бутстрапер
        [SerializeField] private DeployZoneHighlighter _zones;   // бутстрапер
        [SerializeField] private DeployPreview _preview;         // E8-T4: FeelBuilder; може бути null

        private CardPlayService _service;
        private PlayerSide _side;

        /// <summary>Слот вибраної карти (0..3) або −1.</summary>
        public int SelectedIndex { get; private set; } = -1;

        public CardData SelectedCard => SelectedIndex < 0 ? null : _side.Deck.Hand[SelectedIndex];

        /// <summary>Вибір змінився: новий слот або −1.</summary>
        public event Action<int> SelectionChanged;

        /// <summary>Клік не пройшов: причина.</summary>
        public event Action<PlayResult> PlayRejected;

        public void Setup(Camera camera, DeployZoneHighlighter zones)
        {
            _camera = camera;
            _zones = zones;
        }

        /// <summary>E8-T4: підказка розміщення під курсором (FeelBuilder). Без неї ввід працює як раніше.</summary>
        public void SetupPreview(DeployPreview preview)
        {
            _preview = preview;
        }

        public void Init(CardPlayService service, PlayerSide side)
        {
            _service = service;
            _side = side;
            SelectedIndex = -1;
        }

        /// <summary>Вибирає карту зі слота (викликає HUD). Зони показуються лише для Troop.</summary>
        public void SelectCard(int handIndex)
        {
            if (handIndex < 0 || handIndex >= Deck.HandSize)
            {
                throw new ArgumentOutOfRangeException(nameof(handIndex));
            }
            SelectedIndex = handIndex;
            UpdateZones();
            SelectionChanged?.Invoke(SelectedIndex);
        }

        public void ClearSelection()
        {
            if (SelectedIndex < 0)
            {
                return;
            }
            SelectedIndex = -1;
            UpdateZones();
            SelectionChanged?.Invoke(-1);
        }

        /// <summary>Грає вибрану карту в світовій точці. Ok → вибір знімається; відмова → PlayRejected, вибір лишається.</summary>
        public PlayResult TryPlayAt(Vector2 worldPoint)
        {
            if (SelectedIndex < 0)
            {
                throw new InvalidOperationException("PlayerInputController: карту не вибрано.");
            }
            PlayResult result = _service.TryPlay(_side, SelectedIndex, worldPoint);
            if (result == PlayResult.Ok)
            {
                ClearSelection();
            }
            else
            {
                PlayRejected?.Invoke(result);
            }
            return result;
        }

        private void UpdateZones()
        {
            if (_zones != null)
            {
                _zones.SetVisible(SelectedCard != null && SelectedCard.kind == CardKind.Troop);
            }
        }

        // Єдине місце читання миші/клавіатури (§Р1): без Action Map, напряму з пристроїв.
        private void Update()
        {
            if (_service == null)
            {
                return;
            }
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            bool cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
            if (cancel)
            {
                ClearSelection();
                return;
            }
            UpdatePreview(mouse);
            if (SelectedIndex < 0 || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;                                                   // клік по кнопці/карті, не по полю
            }
            Vector2 world = _camera.ScreenToWorldPoint(mouse.position.ReadValue());
            TryPlayAt(world);
        }

        // E8-T4: привид/коло під курсором, поки вибрано карту; над UI (картки, панелі) — сховано.
        private void UpdatePreview(Mouse mouse)
        {
            if (_preview == null)
            {
                return;
            }
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (SelectedCard == null || mouse == null || overUi)
            {
                _preview.Hide();
                return;
            }
            _preview.Track(SelectedCard, _camera.ScreenToWorldPoint(mouse.position.ReadValue()));
        }
    }
}
