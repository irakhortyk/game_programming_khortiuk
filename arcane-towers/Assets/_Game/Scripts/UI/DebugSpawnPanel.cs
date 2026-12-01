// ============================================================
// Клас: DebugSpawnPanel
// Відповідальність: dev-панель (IMGUI) для ручної перевірки «сірої» битви: спавн Воїна гравця/ворога на лівій/правій дорозі, вбити ліву ворожу башту,
//   швидкість ×1/×4. Малюється лише коли ArenaConfig.showDebug = true і лише в Editor або Development Build (E6-T4: у релізному exe OnGUI
//   вирізано `#if UNITY_EDITOR || UNITY_ENABLE_CHECKS` — заміна застарілого DEVELOPMENT_BUILD; компонент лишається, щоб сцена не мала missing script). Не справжній UI гри.
// Хто викликає / від чого залежить: Unity → OnGUI (дозволений виняток CLAUDE.md для dev-інструмента); живе на Systems — UnitFactory і ArenaInstaller
//   бере через GetComponent; ArenaConfig і UnitData Воїна проставляє ArenaBootstrapper через Setup. AgentScripts/Stage1Scenarios викликає Spawn/KillTower.
// Ключові правила GDD: §Р4 — спавн на краю свого боку (y = ±(HalfHeight − 2)).
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class DebugSpawnPanel : MonoBehaviour
    {
        private const float SpawnMarginFromEdge = 2f;
        private static readonly Rect PanelRect = new Rect(10f, 10f, 190f, 250f);

        [SerializeField] private ArenaConfig _config;
        [SerializeField] private UnitData _warrior;

        private UnitFactory _factory;
        private ArenaInstaller _installer;

        /// <summary>Проставляє конфіг арени і дані Воїна. Викликає ArenaBootstrapper.</summary>
        public void Setup(ArenaConfig config, UnitData warrior)
        {
            _config = config;
            _warrior = warrior;
        }

        /// <summary>Воїн команди team на дорозі lane, на краю свого боку арени.</summary>
        public Unit Spawn(Team team, LaneId lane)
        {
            EnsureRefs();
            float x = lane == LaneId.Left ? _config.leftLaneX : _config.rightLaneX;
            float y = -(_config.HalfHeight - SpawnMarginFromEdge) * TeamUtil.ForwardY(team);   // гравець знизу (−14), ворог згори (+14)
            return _factory.Spawn(_warrior, team, lane, new Vector2(x, y));
        }

        /// <summary>Миттєво знищує башту команди на дорозі (перевірка переходу юнітів до фортеці).</summary>
        public void KillTower(Team team, LaneId lane)
        {
            EnsureRefs();
            Tower tower = _installer.Context.GetTower(team, lane);
            if (tower != null && tower.IsAlive)
            {
                tower.TakeDamage(tower.Health.Max);
            }
        }

#if UNITY_EDITOR || UNITY_ENABLE_CHECKS   // Unity 6.6: DEVELOPMENT_BUILD застаріло (UAC0009); Editor і Development/Checked-білд визначають UNITY_ENABLE_CHECKS
        // Лічильник голосів звуку (E5-T2): активні / ліміт і пік за матч; AudioManager живе на тому ж Systems.
        private string VoicesLabel()
        {
            var audio = GetComponent<ArcaneTowers.Audio.AudioManager>();
            return audio == null ? "" : "  voices: " + audio.ActiveVoices + "/" + ArcaneTowers.Audio.VoiceLimiter.TotalVoices + " (peak " + audio.PeakVoices + ")";
        }

        // Dev-інструмент: OnGUI дозволено. Вимкнено прапорцем showDebug.
        private void OnGUI()
        {
            if (_config == null || !_config.showDebug)
            {
                return;
            }
            GUILayout.BeginArea(PanelRect, GUI.skin.box);
            GUILayout.Label("Debug (E1)  units: " + UnitRegistry.All.Count + "  t=" + Time.timeSinceLevelLoad.ToString("F0") + VoicesLabel());
            if (GUILayout.Button("P Warrior L")) Spawn(Team.Player, LaneId.Left);
            if (GUILayout.Button("P Warrior R")) Spawn(Team.Player, LaneId.Right);
            if (GUILayout.Button("E Warrior L")) Spawn(Team.Enemy, LaneId.Left);
            if (GUILayout.Button("E Warrior R")) Spawn(Team.Enemy, LaneId.Right);
            if (GUILayout.Button("Kill E Tower L")) KillTower(Team.Enemy, LaneId.Left);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("x1 speed")) Time.timeScale = 1f;
            if (GUILayout.Button("x4 speed")) Time.timeScale = 4f;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
#endif

        private void EnsureRefs()
        {
            if (_factory == null)
            {
                _factory = GetComponent<UnitFactory>();
            }
            if (_installer == null)
            {
                _installer = GetComponent<ArenaInstaller>();
            }
        }
    }
}
