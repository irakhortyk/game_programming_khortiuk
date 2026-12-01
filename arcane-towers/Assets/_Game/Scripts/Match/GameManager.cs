// ============================================================
// Клас: GameManager
// Відповідальність: стан матчу (Ready / Playing / Ended), таймер 4:00, щокадрова перевірка умов завершення через MatchRules; створює PlayerSide
//   обох сторін (енергія з MatchRulesData, колода з DeckData і System.Random(seed)) і тикає їхню енергію;
//   кидає MatchStarted / MatchEnded у GameEvents і пише «Match ended: X» у консоль. Після Ended більше не тикає.
// Хто викликає / від чого залежить: ArenaInstaller.Start → Init(rules, ctx, loop, decks, seed) і StartMatch(); BattleLoop → Tick(dt) і читає State
//   (крокує лише при Playing). Читає споруди з ArenaContext, цифри — з MatchRulesData. HUD/ШІ читають TimeLeft/Elapsed/State. GameManagerTests.
// Ключові правила GDD: §1 — матч 240 с; фортеця впала → кінець одразу; інакше за баштами → HP → нічия (див. MatchRules).
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Match
{
    public class GameManager : MonoBehaviour, ITickable
    {
        private static readonly LaneId[] Lanes = { LaneId.Left, LaneId.Right };

        private MatchRulesData _rules;
        private ArenaContext _ctx;
        private BattleLoop _loop;
        private float _elapsed;
        private bool _finalMinuteRaised;   // FinalMinuteStarted кидається один раз за матч (E5-T3)

        public MatchState State { get; private set; } = MatchState.Ready;

        /// <summary>Сторона гравця: енергія і колода.</summary>
        public PlayerSide Player { get; private set; }

        /// <summary>Сторона ворога (ШІ).</summary>
        public PlayerSide Enemy { get; private set; }

        /// <summary>Результат; None, поки матч триває.</summary>
        public MatchOutcome Outcome { get; private set; } = MatchOutcome.None;

        /// <summary>Секунд від StartMatch (для EnergyBank.Tick і HUD).</summary>
        public float Elapsed => _elapsed;

        public float MatchDuration => _rules.matchDuration;

        /// <summary>Остання хвилина: енергія йде вдвічі швидше (HUD червонить таймер).</summary>
        public bool IsDoubleRate => _elapsed >= _rules.doubleRateAt;

        /// <summary>Секунд до кінця; сеттер — для налагодження (eval) і тестів: пересуває Elapsed.</summary>
        public float TimeLeft
        {
            get => Mathf.Max(0f, _rules.matchDuration - _elapsed);
            set => _elapsed = _rules.matchDuration - value;
        }

        /// <summary>Зберігає посилання, створює обидві сторони (seed і seed + 1 для тасування), скидає стан у Ready і реєструється в BattleLoop.</summary>
        public void Init(MatchRulesData rules, ArenaContext ctx, BattleLoop loop, DeckData playerDeck, DeckData enemyDeck, int seed)
        {
            _rules = rules;
            _ctx = ctx;
            _loop = loop;
            Player = new PlayerSide(Team.Player, new EnergyBank(rules), new Deck(playerDeck.cards, new System.Random(seed)));
            Enemy = new PlayerSide(Team.Enemy, new EnergyBank(rules), new Deck(enemyDeck.cards, new System.Random(seed + 1)));
            _elapsed = 0f;
            _finalMinuteRaised = false;
            Outcome = MatchOutcome.None;
            State = MatchState.Ready;
            _loop.Register(this);
        }

        /// <summary>Запускає таймер і переводить у Playing. Реєстр і події не чистить — це робить ArenaInstaller.Start до Init споруд.</summary>
        public void StartMatch()
        {
            _elapsed = 0f;
            _finalMinuteRaised = false;
            Outcome = MatchOutcome.None;
            State = MatchState.Playing;
            GameEvents.RaiseMatchStarted();
        }

        public PlayerSide GetSide(Team team)
        {
            return team == Team.Player ? Player : Enemy;
        }

        /// <summary>Крок матчу: час, енергія обох сторін, зрізи сторін, перевірка правил. Поза Playing нічого не робить.</summary>
        public void Tick(float dt)
        {
            if (State != MatchState.Playing)
            {
                return;
            }
            _elapsed += dt;
            Player.Energy.Tick(dt, _elapsed);
            Enemy.Energy.Tick(dt, _elapsed);
            if (!_finalMinuteRaised && IsDoubleRate)
            {
                _finalMinuteRaised = true;              // той самий поріг, що й подвійна енергія (180 с)
                GameEvents.RaiseFinalMinuteStarted();
            }
            bool timeUp = _elapsed >= _rules.matchDuration;
            if (timeUp)
            {
                _elapsed = _rules.matchDuration;
            }
            MatchOutcome outcome = MatchRules.Evaluate(Snapshot(Team.Player), Snapshot(Team.Enemy), timeUp);
            if (outcome != MatchOutcome.None)
            {
                End(outcome);
            }
        }

        /// <summary>Зріз сторони: жива фортеця, сума HP її споруд, кількість знищених нею ворожих башт.</summary>
        public SideSnapshot Snapshot(Team team)
        {
            Team enemy = TeamUtil.Opposite(team);
            Tower fortress = _ctx.GetFortress(team);
            var s = new SideSnapshot
            {
                fortressAlive = fortress.IsAlive,
                totalStructureHp = fortress.Health.Current
            };
            foreach (LaneId lane in Lanes)
            {
                s.totalStructureHp += _ctx.GetTower(team, lane).Health.Current;   // мертва башта має Current = 0
                if (!_ctx.GetTower(enemy, lane).IsAlive)
                {
                    s.towersDestroyedByThisSide++;
                }
            }
            return s;
        }

        private void End(MatchOutcome outcome)
        {
            State = MatchState.Ended;
            Outcome = outcome;
            Debug.Log("Match ended: " + outcome);
            GameEvents.RaiseMatchEnded(outcome);
        }
    }
}
