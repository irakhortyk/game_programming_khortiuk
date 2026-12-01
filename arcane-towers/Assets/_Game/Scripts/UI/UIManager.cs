// ============================================================
// Клас: UIManager
// Відповідальність: зв'язує HUD з логікою: слухає EnergyBank.Changed, Deck.Changed, PlayerInputController.SelectionChanged, GameEvents.MatchEnded;
//   таймер оновлює в LateUpdate (дозволений виняток — лише візуал). Клік по карті → PlayerInputController.SelectCard; стартове меню → вибір рівня і «Грати»
//   (callback onPlay з ArenaInstaller); Restart → перезавантаження сцени з тим самим рівнем; «Меню» → MatchSettings.Clear + перезавантаження. Нічого не рахує.
// Хто викликає / від чого залежить: ArenaInstaller.Start → Init(game, side, input, profiles, onPlay) і ShowStartPanel(); HudBuilder → Setup(views).
//   Views: TimerView, EnergyBarView, CardSlotView ×4 + next, EndScreenView, StartPanelView, StructureHpBar ×6, BattleHudView (E8-T3: бокові панелі,
//   сховані в меню; картці передає частку накопиченої ціни). Відписується від GameEvents в OnDestroy.
// Ключові правила GDD: HUD — таймер, енергія, 4 карти + наступна, HP споруд, екран результату, Restart; рівні складності; новий матч без розробника.
// ============================================================
using System;
using ArcaneTowers.AI;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.UI
{
    public class UIManager : MonoBehaviour
    {
        private const int DefaultLevel = 1;                  // Normal у порядку Easy, Normal, Hard

        [SerializeField] private TimerView _timer;
        [SerializeField] private EnergyBarView _energy;
        [SerializeField] private CardSlotView[] _slots;      // 4 слоти руки
        [SerializeField] private CardSlotView _next;         // наступна з черги
        [SerializeField] private EndScreenView _endScreen;
        [SerializeField] private StartPanelView _startPanel;
        [SerializeField] private StructureHpBar[] _hpBars;   // 6 споруд
        [SerializeField] private VolumeSettingsView _volume; // повзунки гучності в меню (E5-T3); може бути null
        [SerializeField] private BattleHudView _battleHud;   // E8-T3: бокові панелі бою (сховані в меню, рахунок башт); може бути null
        [SerializeField] private ScreenFader _fader;         // E8-T5: затемнення між екранами; може бути null

        private GameManager _game;
        private PlayerSide _side;
        private PlayerInputController _input;
        private AIProfile[] _profiles;
        private Action<AIProfile> _onPlay;

        public EndScreenView EndScreen => _endScreen;
        public StartPanelView StartPanel => _startPanel;
        public TimerView Timer => _timer;

        /// <summary>Натиснуто будь-яку кнопку HUD/меню (картка, рівень, Грати, Ще раз, Меню) — для звуку кліку (E5-T2).</summary>
        public event Action ButtonClicked;

        public void Setup(TimerView timer, EnergyBarView energy, CardSlotView[] slots, CardSlotView next, EndScreenView endScreen, StartPanelView startPanel, StructureHpBar[] hpBars,
            VolumeSettingsView volume = null)
        {
            _timer = timer;
            _energy = energy;
            _slots = slots;
            _next = next;
            _endScreen = endScreen;
            _startPanel = startPanel;
            _hpBars = hpBars;
            _volume = volume;
        }

        /// <summary>E8-T3: HUD бою (бокові панелі). Окремо від Setup, щоб старі виклики Setup лишились сумісні.</summary>
        public void SetupBattleHud(BattleHudView battleHud, ScreenFader fader = null)
        {
            _battleHud = battleHud;
            _fader = fader;
        }

        /// <summary>Підписки на події логіки та кнопки; перший показ. profiles — рівні в порядку кнопок меню; onPlay — старт матчу з вибраним рівнем.</summary>
        public void Init(GameManager game, PlayerSide side, PlayerInputController input, AIProfile[] profiles, Action<AIProfile> onPlay)
        {
            _game = game;
            _side = side;
            _input = input;
            _profiles = profiles;
            _onPlay = onPlay;
            _side.Energy.Changed += OnEnergyChanged;
            _side.Deck.Changed += RefreshCards;
            _input.SelectionChanged += OnSelectionChanged;
            _input.PlayRejected += OnPlayRejected;
            GameEvents.MatchEnded += OnMatchEnded;
            if (_battleHud != null) _battleHud.Init(game, Menu);
            foreach (CardSlotView slot in _slots)
            {
                slot.Bind(OnCardClicked);
            }
            _endScreen.Bind(Restart, Menu);
            _startPanel.Bind(OnLevelClicked, Play);
            _startPanel.SetSelected(DefaultLevel);
            foreach (StructureHpBar bar in _hpBars)
            {
                bar.Init();
            }
            if (_volume != null) _volume.Init();             // після Start мікшера — SetFloat уже діє
            _endScreen.Hide();
            _startPanel.Hide();
            RefreshEnergy();
            RefreshCards();
        }

        /// <summary>Показати меню рівнів (рівень ще не вибрано).</summary>
        public void ShowStartPanel()
        {
            _startPanel.Show();
            if (_battleHud != null) _battleHud.SetVisible(false);
        }

        private void OnDestroy()
        {
            GameEvents.MatchEnded -= OnMatchEnded;
        }

        // Таймер щокадру: це лише текст, подій часу логіка не кидає.
        private void LateUpdate()
        {
            if (_game != null) _timer.Show(_game.TimeLeft, _game.IsDoubleRate);
        }

        private void OnEnergyChanged(float current)
        {
            RefreshEnergy();
            RefreshCards();                                   // затемнення карт залежить від енергії
        }

        private void OnSelectionChanged(int index)
        {
            RefreshCards();
        }

        // E8-T4: відмова розіграшу — вибрана картка тремтить.
        private void OnPlayRejected(PlayResult result)
        {
            if (_input.SelectedIndex >= 0)
            {
                _slots[_input.SelectedIndex].Reject();
            }
        }

        private void RefreshEnergy()
        {
            _energy.Show(_side.Energy.Current, _side.Energy.Max);
        }

        private void RefreshCards()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                CardData card = _side.Deck.Hand[i];
                float progress = card.cost > 0 ? _side.Energy.Current / card.cost : 1f;   // скільки ціни вже накопичено — для затемнення картки
                _slots[i].Show(card, _side.Energy.CanAfford(card.cost), i == _input.SelectedIndex, progress);
            }
            _next.Show(_side.Deck.NextInQueue, true, false);
        }

        private void OnMatchEnded(MatchOutcome outcome)
        {
            _endScreen.Show(outcome, _game.Snapshot(Team.Player), _game.Snapshot(Team.Enemy));
        }

        private void OnCardClicked(int index)
        {
            ButtonClicked?.Invoke();
            _input.SelectCard(index);
        }

        private void OnLevelClicked(int index)
        {
            ButtonClicked?.Invoke();
            _startPanel.SetSelected(index);
        }

        private void Play()
        {
            ButtonClicked?.Invoke();
            Transition(() =>
            {
                _startPanel.Hide();
                _onPlay(_profiles[_startPanel.Selected]);
            });
        }

        // Перезавантаження сцени: усі об'єкти створюються заново, ArenaInstaller.Start чистить статику і стартує той самий рівень.
        private void Restart()
        {
            ButtonClicked?.Invoke();   // E8-T5: за час затемнення клік чути повністю
            Transition(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
        }

        // E8-T5: дія — посеред затемнення (ScreenFader); без нього — одразу.
        private void Transition(Action action)
        {
            if (_fader != null) _fader.FadeThrough(action);
            else action();
        }

        private void Menu()
        {
            MatchSettings.Clear();
            Restart();
        }
    }
}
