// ============================================================
// Клас: ArenaInstaller
// Відповідальність: точка входу сцени Arena — у Start збирає ArenaContext, ініціалізує UnitFactory/SpellCaster, усі споруди (Init), GameManager
//   (з правилами, колодами й seed), гейт BattleLoop, CardPlayService, ввід гравця, UIManager. Якщо рівень уже вибрано (MatchSettings — Restart), одразу
//   StartMatchWith(profile): мозок ШІ (Score/Random), AIController.Init, StartMatch; інакше показує StartPanel, і «Грати» викликає StartMatchWith.
//   Чистить UnitRegistry і GameEvents (статика переживає перезавантаження сцени).
// Хто викликає / від чого залежить: Unity викликає Start (дозволений виняток CLAUDE.md); посилання проставляє ArenaBootstrapper через Setup (сцена)
//   , SetupData (асети) і SetupUi (HUD). Усі системи живуть на тому ж Systems (GetComponent). Context/Loop/Game/CardPlay читають спавнери, HUD, ШІ.
// Ключові правила GDD: §Р3 — залежності через [SerializeField], які проставляє бутстрапер, + Init(...).
// ============================================================
using System;
using ArcaneTowers.AI;
using ArcaneTowers.Audio;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public class ArenaInstaller : MonoBehaviour
    {
        [Header("Сцена (Setup)")]
        [SerializeField] private BattleLoop _loop;
        [SerializeField] private ArenaConfig _config;
        [SerializeField] private LanePath[] _lanes;         // [0] ліва, [1] права — індекс = LaneId
        [SerializeField] private Tower[] _playerTowers;     // так само
        [SerializeField] private Tower _playerFortress;
        [SerializeField] private Tower[] _enemyTowers;
        [SerializeField] private Tower _enemyFortress;

        [Header("Асети (SetupData)")]
        [SerializeField] private TowerData _towerData;
        [SerializeField] private TowerData _fortressData;
        [SerializeField] private MatchRulesData _rules;
        [SerializeField] private DeckData _playerDeck;
        [SerializeField] private DeckData _enemyDeck;
        [SerializeField] private AIProfile[] _aiProfiles;   // Easy, Normal, Hard — порядок кнопок меню

        [Header("UI (SetupUi)")]
        [SerializeField] private UIManager _ui;
        [SerializeField] private DamageNumbers _damageNumbers;   // E8-T4, може бути null
        [SerializeField] private CameraShake _cameraShake;       // E8-T4, може бути null

        /// <summary>Головний цикл бою (для спавнерів юнітів).</summary>
        public BattleLoop Loop => _loop;

        /// <summary>«Карта» арени; доступна після Start.</summary>
        public ArenaContext Context { get; private set; }

        /// <summary>Менеджер матчу (на тому ж Systems); доступний після Start.</summary>
        public GameManager Game { get; private set; }

        /// <summary>Сервіс розіграшу карт для обох сторін; доступний після Start.</summary>
        public CardPlayService CardPlay { get; private set; }

        private int _seed;

        /// <summary>Посилання на об'єкти сцени. Викликає ArenaBootstrapper під час генерації.</summary>
        public void Setup(BattleLoop loop, ArenaConfig config, LanePath[] lanes, Tower[] playerTowers, Tower playerFortress, Tower[] enemyTowers, Tower enemyFortress)
        {
            _loop = loop;
            _config = config;
            _lanes = lanes;
            _playerTowers = playerTowers;
            _playerFortress = playerFortress;
            _enemyTowers = enemyTowers;
            _enemyFortress = enemyFortress;
        }

        /// <summary>Посилання на асети даних. Викликає ArenaBootstrapper під час генерації.</summary>
        public void SetupData(TowerData towerData, TowerData fortressData, MatchRulesData rules, DeckData playerDeck, DeckData enemyDeck, AIProfile[] aiProfiles)
        {
            _towerData = towerData;
            _fortressData = fortressData;
            _rules = rules;
            _playerDeck = playerDeck;
            _enemyDeck = enemyDeck;
            _aiProfiles = aiProfiles;
        }

        /// <summary>Посилання на HUD. Викликає ArenaBootstrapper.</summary>
        public void SetupUi(UIManager ui)
        {
            _ui = ui;
        }

        /// <summary>E8-T4 (FeelBuilder): відгуки вигляду, яким потрібна підписка після GameEvents.ClearAll. Можуть бути null.</summary>
        public void SetupFeel(DamageNumbers damageNumbers, CameraShake cameraShake)
        {
            _damageNumbers = damageNumbers;
            _cameraShake = cameraShake;
        }

        // Точка входу сцени. Реєстр статичний і переживає перезапуск Play — тому спершу Clear.
        private void Start()
        {
            UnitRegistry.Clear();
            GameEvents.ClearAll();                            // до підписок HUD; старі підписники вже знищені зі сценою
            Context = new ArenaContext(_config, _lanes, _playerTowers, _playerFortress, _enemyTowers, _enemyFortress);
            Context.Factory = GetComponent<UnitFactory>();
            Context.Factory.Init(_loop, Context);
            Context.Spells = GetComponent<SpellCaster>();
            Context.Spells.Init(_loop);
            InitSide(Team.Player, _playerTowers, _playerFortress);
            InitSide(Team.Enemy, _enemyTowers, _enemyFortress);
            Game = GetComponent<GameManager>();
            _seed = Environment.TickCount;                    // seed з годинника: щоразу інше тасування й інші рішення ШІ (E6 передасть фіксований)
            Game.Init(_rules, Context, _loop, _playerDeck, _enemyDeck, _seed);
            _loop.SetGameManager(Game);
            CardPlay = new CardPlayService(Context, Game);
            PlayerInputController input = GetComponent<PlayerInputController>();
            input.Init(CardPlay, Game.Player);
            _ui.Init(Game, Game.Player, input, _aiProfiles, StartMatchWith);
            VfxManager vfx = GetComponent<VfxManager>();       // представлення ефектів (E4-T7); без нього гра працює
            if (vfx != null)
            {
                vfx.Init();
            }
            if (_damageNumbers != null)
            {
                _damageNumbers.Init(Context);                 // E8-T4: числа урону — лише вигляд
            }
            if (_cameraShake != null)
            {
                _cameraShake.Init();                          // E8-T4: трясіння камери — лише вигляд
            }
            AudioManager audio = GetComponent<AudioManager>(); // звук (E5-T2): теж лише слухає події
            if (audio != null)
            {
                audio.Init(input, _ui, _seed + 3);
            }
            MusicPlayer music = GetComponent<MusicPlayer>();   // музика (E5-T3): меню тихо, бій, остання хвилина, фейд-аут
            if (music != null)
            {
                music.Init(Game);
            }
            if (MatchSettings.SelectedProfile != null)
            {
                StartMatchWith(MatchSettings.SelectedProfile);   // Restart того ж рівня
            }
            else
            {
                _ui.ShowStartPanel();
            }
        }

        /// <summary>Рівень вибрано (меню або Restart): запам'ятати, створити мозок ШІ, увімкнути AIController, стартувати матч.</summary>
        public void StartMatchWith(AIProfile profile)
        {
            MatchSettings.Select(profile);
            int brainSeed = profile.seed != 0 ? profile.seed : _seed + 2;
            IAIBrain brain = MatchSettings.UseScoreBrain ? new ScoreBrain(profile, new System.Random(brainSeed)) : new RandomBrain(new System.Random(brainSeed));
            GetComponent<AIController>().Init(Game.Enemy, CardPlay, brain, profile, Game, Context, _loop);
            Game.StartMatch();
        }

        private void InitSide(Team team, Tower[] towers, Tower fortress)
        {
            for (int i = 0; i < towers.Length; i++)
            {
                towers[i].Init(_towerData, team, (LaneId)i, _loop);
                BindView(towers[i]);
            }
            fortress.Init(_fortressData, team, null, _loop);
            BindView(fortress);
        }

        // Вигляд споруди (E4-T5) підписується на Health після Init; у тестах TowerView немає.
        private static void BindView(Tower tower)
        {
            TowerView view = tower.GetComponent<TowerView>();
            if (view != null)
            {
                view.Bind(tower);
            }
        }
    }
}
