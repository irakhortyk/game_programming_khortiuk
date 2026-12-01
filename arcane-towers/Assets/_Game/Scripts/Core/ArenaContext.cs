// ============================================================
// Клас: ArenaContext
// Відповідальність: «карта» арени для логіки: конфіг, обидві дороги, усі споруди за командою/дорогою; відповідає, куди йти юніту на дорозі.
// Хто викликає / від чого залежить: будує ArenaInstaller.Start; передається в Unit.Init; читають Unit/UnitMovement, пізніше CardPlayService і ШІ.
//   Звичайний клас (не MonoBehaviour) — у тестах збирається вручну. Factory і Spells проставляє ArenaInstaller (UnitFactory і SpellCaster на Systems).
// Ключові правила GDD: п.5 — «якщо ворогів поблизу немає — рухається своєю дорогою до ворожої башти, після її знищення — до фортеці».
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public class ArenaContext
    {
        private readonly LanePath[] _lanes;        // індекс = LaneId
        private readonly Tower[] _playerTowers;    // індекс = LaneId
        private readonly Tower _playerFortress;
        private readonly Tower[] _enemyTowers;
        private readonly Tower _enemyFortress;

        public ArenaConfig Config { get; }

        /// <summary>Фабрика юнітів/снарядів зі спрайтами; null у тестах (тоді снаряди без спрайта).</summary>
        public UnitFactory Factory { get; set; }

        /// <summary>Застосовує заклинання обох сторін; у тестах — власний екземпляр або null.</summary>
        public SpellCaster Spells { get; set; }

        public ArenaContext(ArenaConfig config, LanePath[] lanes, Tower[] playerTowers, Tower playerFortress, Tower[] enemyTowers, Tower enemyFortress)
        {
            Config = config;
            _lanes = lanes;
            _playerTowers = playerTowers;
            _playerFortress = playerFortress;
            _enemyTowers = enemyTowers;
            _enemyFortress = enemyFortress;
        }

        /// <summary>Дорога за ідентифікатором.</summary>
        public LanePath GetLane(LaneId lane)
        {
            return _lanes[(int)lane];
        }

        /// <summary>Точка мосту дороги: x моста з конфігу, y — середина річки.</summary>
        public Vector2 GetBridge(LaneId lane)
        {
            float x = lane == LaneId.Left ? Config.bridgeLeftX : Config.bridgeRightX;
            return new Vector2(x, (Config.riverMinY + Config.riverMaxY) * 0.5f);
        }

        /// <summary>Фортеця команди.</summary>
        public Tower GetFortress(Team team)
        {
            return team == Team.Player ? _playerFortress : _enemyFortress;
        }

        /// <summary>Башта команди на дорозі (може бути вже мертва).</summary>
        public Tower GetTower(Team team, LaneId lane)
        {
            Tower[] towers = team == Team.Player ? _playerTowers : _enemyTowers;
            return towers[(int)lane];
        }

        /// <summary>Ціль дороги для атакувальника: ворожа башта цієї дороги, доки жива; далі — ворожа фортеця.</summary>
        public Tower GetLaneObjective(Team attacker, LaneId lane)
        {
            Tower tower = GetTower(TeamUtil.Opposite(attacker), lane);
            if (tower != null && tower.IsAlive)
            {
                return tower;
            }
            return GetFortress(TeamUtil.Opposite(attacker));
        }
    }
}
