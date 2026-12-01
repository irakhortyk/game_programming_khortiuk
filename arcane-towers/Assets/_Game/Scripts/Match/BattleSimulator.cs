// ============================================================
// Клас: BattleSimulator
// Відповідальність: headless-матч ШІ проти ШІ без Play Mode і графіки: будує мінімальний світ кодом (дороги з waypoint-ами, 6 башт, BattleLoop,
//   UnitFactory у headless-режимі, SpellCaster, GameManager, CardPlayService, 2 AIController), крутить BattleLoop.Step(dt) до MatchEnded
//   (або 240/dt кроків), рахує карти, спавни/смерті й шкоду спорудам за типом юніта, збирає SimResult і прибирає все DestroyImmediate. Працює в EditMode, бо вся логіка — Init/Tick, а вигляд/звук — лише підписники подій, яких тут немає.
// Хто викликає / від чого залежить: SimulationTests, звіт балансу (E6-T2). Той самий код, що й ArenaInstaller.Start, але без сцени. Детермінізм: System.Random(seed).
// Ключові правила GDD: §Р3 (Init/Tick через BattleLoop), §Р4 (waypoint-и −12/−7/0/7/12, як у ArenaBootstrapper), §8 (ШІ за тими ж правилами).
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Match
{
    public class BattleSimulator
    {
        private static readonly float[] WaypointY = { -12f, -7f, 0f, 7f, 12f };   // як у ArenaBootstrapper (§Р4)

        private GameObject _root;
        private ArenaConfig _arena;       // копія з showDebug = false, щоб ШІ не спамив у консоль
        private Texture2D _texture;
        private Sprite _square;
        private SimResult _result;

        /// <summary>Один матч за конфігом; після повернення в сцені нічого не лишається.</summary>
        public static SimResult Run(SimConfig cfg)
        {
            var sim = new BattleSimulator();
            try
            {
                return sim.RunInternal(cfg);
            }
            finally
            {
                sim.Cleanup();
            }
        }

        private SimResult RunInternal(SimConfig cfg)
        {
            UnitRegistry.Clear();
            GameEvents.ClearAll();
            _result = new SimResult { seed = cfg.seed };
            _arena = Object.Instantiate(cfg.arena);
            _arena.showDebug = false;
            _root = new GameObject("Sim");
            BattleLoop loop = _root.AddComponent<BattleLoop>();
            LanePath[] lanes = { Lane(LaneId.Left, _arena.leftLaneX), Lane(LaneId.Right, _arena.rightLaneX) };
            Tower[] pTowers = { Tower("P_Tower_L", _arena.playerLeftTower), Tower("P_Tower_R", _arena.playerRightTower) };
            Tower pFortress = Tower("P_Fortress", _arena.playerFortress);
            Tower[] eTowers = { Tower("E_Tower_L", ArenaConfig.Mirror(_arena.playerLeftTower)), Tower("E_Tower_R", ArenaConfig.Mirror(_arena.playerRightTower)) };
            Tower eFortress = Tower("E_Fortress", ArenaConfig.Mirror(_arena.playerFortress));
            var ctx = new ArenaContext(_arena, lanes, pTowers, pFortress, eTowers, eFortress);
            ctx.Factory = _root.AddComponent<UnitFactory>();
            _square = MakeSquare();
            ctx.Factory.Setup(_square, _root.transform);
            ctx.Factory.SetHeadless(true);
            ctx.Factory.Init(loop, ctx);
            ctx.Spells = _root.AddComponent<SpellCaster>();
            ctx.Spells.Init(loop);
            InitSide(cfg, Team.Player, pTowers, pFortress, loop);
            InitSide(cfg, Team.Enemy, eTowers, eFortress, loop);
            GameManager game = _root.AddComponent<GameManager>();
            game.Init(cfg.rules, ctx, loop, cfg.deckA, cfg.deckB, cfg.seed);
            loop.SetGameManager(game);
            var service = new CardPlayService(ctx, game);
            _root.AddComponent<AIController>().Init(game.Player, service, Brain(cfg.profileA, cfg.seed + 2), cfg.profileA, game, ctx, loop);
            _root.AddComponent<AIController>().Init(game.Enemy, service, Brain(cfg.profileB, cfg.seed + 3), cfg.profileB, game, ctx, loop);
            GameEvents.CardPlayed += OnCardPlayed;
            GameEvents.UnitSpawned += OnUnitSpawned;
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.AttackPerformed += OnAttack;
            game.StartMatch();
            int maxSteps = Mathf.CeilToInt(cfg.rules.matchDuration / cfg.dt) + 1;
            while (game.State == MatchState.Playing && _result.steps < maxSteps)
            {
                loop.Step(cfg.dt);
                _result.steps++;
            }
            _result.outcome = game.Outcome;
            _result.duration = game.Elapsed;
            _result.a = game.Snapshot(Team.Player);
            _result.b = game.Snapshot(Team.Enemy);
            _result.wastedEnergyA = game.Player.Energy.Wasted;
            _result.wastedEnergyB = game.Enemy.Energy.Wasted;
            return _result;
        }

        private void OnCardPlayed(Team team, CardData card, Vector2 point)
        {
            Dictionary<string, int> cards = team == Team.Player ? _result.cardsA : _result.cardsB;
            cards.TryGetValue(card.cardId, out int n);
            cards[card.cardId] = n + 1;
        }

        private void OnUnitSpawned(ITargetable unit)
        {
            if (unit.Team == Team.Player) _result.spawnedA++; else _result.spawnedB++;
        }

        // Шкода спорудам за типом юніта (атака = data.damage; снаряди не промахуються). Заклинання сюди не входять — у звіті це «решта».
        private void OnAttack(object attacker, ITargetable target)
        {
            if (!(attacker is Unit u) || !(target is Tower))
            {
                return;
            }
            Dictionary<string, float> d = u.Team == Team.Player ? _result.structureDamageByA : _result.structureDamageByB;
            d.TryGetValue(u.Data.displayName, out float sum);
            d[u.Data.displayName] = sum + u.Data.damage;
        }

        private void OnUnitDied(ITargetable unit)
        {
            if (unit.Team == Team.Player) _result.diedA++; else _result.diedB++;
        }

        // Мозок як в ArenaInstaller.StartMatchWith: ScoreBrain або RandomBrain за профілем. AIProfile.seed тут ігнорується: у симуляції два ШІ,
        // і спільний seed з профілю зробив би їхні рішення дзеркальними (Easy vs Easy завжди нічия). Керує лише SimConfig.seed (+2 / +3 на сторону).
        private static IAIBrain Brain(AIProfile profile, int seed)
        {
            var rng = new System.Random(seed);
            return profile.useScoreBrain ? new ScoreBrain(profile, rng) : (IAIBrain)new RandomBrain(rng);
        }

        private static void InitSide(SimConfig cfg, Team team, Tower[] towers, Tower fortress, BattleLoop loop)
        {
            for (int i = 0; i < towers.Length; i++)
            {
                towers[i].Init(cfg.tower, team, (LaneId)i, loop);
            }
            fortress.Init(cfg.fortress, team, null, loop);
        }

        private LanePath Lane(LaneId id, float x)
        {
            var lane = new GameObject("Lane_" + id);
            lane.transform.SetParent(_root.transform);
            var points = new Transform[WaypointY.Length];
            for (int i = 0; i < WaypointY.Length; i++)
            {
                var wp = new GameObject("WP_" + i).transform;
                wp.SetParent(lane.transform);
                wp.position = new Vector3(x, WaypointY[i], 0f);
                points[i] = wp;
            }
            LanePath path = lane.AddComponent<LanePath>();
            path.Setup(id, points);
            return path;
        }

        private Tower Tower(string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            go.transform.position = pos;
            return go.AddComponent<Tower>();
        }

        // Білий квадрат 2×2 px, PPU 2 → 1×1 тайл: UnitFactory малює ним юнітів і снаряди (розмір через localScale).
        private Sprite MakeSquare()
        {
            _texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            _texture.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
            _texture.Apply();
            return Sprite.Create(_texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);
        }

        private void Cleanup()
        {
            GameEvents.CardPlayed -= OnCardPlayed;
            GameEvents.UnitSpawned -= OnUnitSpawned;
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.AttackPerformed -= OnAttack;
            if (_root != null) Object.DestroyImmediate(_root);
            if (_arena != null) Object.DestroyImmediate(_arena);
            if (_square != null) Object.DestroyImmediate(_square);
            if (_texture != null) Object.DestroyImmediate(_texture);
            UnitRegistry.Clear();
            GameEvents.ClearAll();
        }
    }
}
