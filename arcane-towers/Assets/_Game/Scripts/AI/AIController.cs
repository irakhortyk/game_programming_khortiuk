// ============================================================
// Клас: AIController
// Відповідальність: «руки» ШІ: раз на thinkInterval збирає AIContext, питає IAIBrain і виконує рішення через CardPlayService.TryPlay — ті самі правила,
//   що й у гравця (енергія, зони). Рішення виконується із затримкою reactionDelay (ШІ «бачить», але діє пізніше); поки чекає — нових рішень не приймає.
//   Ніколи не викликає UnitFactory/SpellCaster напряму. Логує лише при ArenaConfig.showDebug.
// Хто викликає / від чого залежить: ArenaInstaller.Start → Init(side, svc, brain, profile, game, arena, loop); BattleLoop → Tick(dt).
//   Залежить від GameManager (стан, час, сторони), ArenaContext, CardPlayService, AIProfile (thinkInterval, reactionDelay). AIControllerTests.
// Ключові правила GDD: §8 — ШІ періодично перевіряє карти і грає за тими ж правилами; §Р3 — Tick з BattleLoop.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEngine;

namespace ArcaneTowers.AI
{
    public class AIController : MonoBehaviour, ITickable
    {
        private PlayerSide _side;
        private CardPlayService _service;
        private IAIBrain _brain;
        private AIProfile _profile;
        private GameManager _game;
        private ArenaContext _arena;
        private float _timer;
        private bool _hasPending;
        private AIAction _pending;
        private float _actAt;                 // Elapsed, коли виконати _pending

        public int Decisions { get; private set; }
        public int Plays { get; private set; }
        public AIAction LastAction { get; private set; }
        public bool HasPending => _hasPending;

        /// <summary>Зберігає посилання, реєструється в циклі. Перше рішення — через thinkInterval після старту.</summary>
        public void Init(PlayerSide side, CardPlayService service, IAIBrain brain, AIProfile profile, GameManager game, ArenaContext arena, BattleLoop loop)
        {
            _side = side;
            _service = service;
            _brain = brain;
            _profile = profile;
            _game = game;
            _arena = arena;
            _timer = profile.thinkInterval;
            _hasPending = false;
            Decisions = 0;
            Plays = 0;
            loop.Register(this);
        }

        public void Tick(float dt)
        {
            if (_game.State != MatchState.Playing)
            {
                return;
            }
            if (_hasPending)
            {
                if (_game.Elapsed >= _actAt)
                {
                    Execute(_pending);
                }
                return;
            }
            _timer -= dt;
            if (_timer > 0f)
            {
                return;
            }
            _timer = _profile.thinkInterval;
            Think();
        }

        private void Think()
        {
            AIContext ctx = AIContext.Build(_side, _game.GetSide(TeamUtil.Opposite(_side.Team)), _arena, _game);
            AIAction action = _brain.Decide(ctx);
            Decisions++;
            LastAction = action;
            if (action.wait)
            {
                Log("чекає: " + action.reason);
                return;
            }
            if (_profile.reactionDelay <= 0f)
            {
                Execute(action);
                return;
            }
            _pending = action;
            _actAt = _game.Elapsed + _profile.reactionDelay;
            _hasPending = true;
        }

        private void Execute(AIAction action)
        {
            _hasPending = false;
            PlayResult result = _service.TryPlay(_side, action.handIndex, action.point);
            if (result == PlayResult.Ok)
            {
                Plays++;
            }
            Log(action.reason + " → " + result + " (score " + action.score.ToString("F2") + ")");
        }

        private void Log(string message)
        {
            if (_arena.Config.showDebug)
            {
                Debug.Log("AI[" + _side.Team + "] t=" + _game.Elapsed.ToString("F1") + " " + message);
            }
        }
    }
}
