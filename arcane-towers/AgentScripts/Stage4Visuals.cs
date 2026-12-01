// ============================================================
// Клас: Stage4Visuals
// Відповідальність: сценарії перевірки графіки етапу 4 у Play: StartNoAi — запускає матч без ШІ й ховає стартове меню (BattleLoop крокує);
//   MeleeAtBridge — Воїн гравця і Воїн ворога за 3 т один від одного на лівому мосту (бій за ~1 с); DroneVsWarrior — Дрон гравця проти Воїна
//   ворога там само (ривок при пострілі); ZoomBridge — камера на лівий міст, ortho 3,5; ZoomReset — камера як у бутстрапера.
// Хто викликає / від чого залежить: агент: Play → `unity command script run --file AgentScripts/Stage4Visuals.cs --entry ArcaneTowers.AgentScripts.Stage4Visuals.<Метод>`.
//   FindAnyObjectByType дозволено (агент-скрипт). Камеру змінює лише в Play — у сцену нічого не записує.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class Stage4Visuals
    {
        private const string UnitsFolder = "Assets/_Game/Data/Units/";
        private static readonly Vector2 BridgeLeft = new Vector2(-5.5f, 0f);
        private static readonly Vector3 DefaultCamPos = new Vector3(0f, 0f, -10f);
        private const float DefaultCamSize = 16.5f;

        /// <summary>Playing без ШІ: GameManager.StartMatch напряму, стартове меню сховане.</summary>
        public static void StartNoAi()
        {
            if (!Application.isPlaying) { Debug.LogError("Stage4Visuals: спершу Play."); return; }
            Application.runInBackground = true;
            var installer = Object.FindAnyObjectByType<ArenaInstaller>();
            installer.Game.StartMatch();
            Object.FindAnyObjectByType<UIManager>().StartPanel.Hide();
            Debug.Log("Stage4Visuals.StartNoAi: state=" + installer.Game.State);
        }

        /// <summary>Воїн гравця (y = −1,5) проти Воїна ворога (y = +1,5) на лівому мосту.</summary>
        public static void MeleeAtBridge()
        {
            Spawn("Warrior", Team.Player, BridgeLeft + new Vector2(0f, -1.5f));
            Spawn("Warrior", Team.Enemy, BridgeLeft + new Vector2(0f, 1.5f));
        }

        /// <summary>Дрон гравця (y = −2) проти Воїна ворога (y = +1,5): Воїн його ігнорує, Дрон стріляє з ривком.</summary>
        public static void DroneVsWarrior()
        {
            Spawn("Drone", Team.Player, BridgeLeft + new Vector2(0f, -2f));
            Spawn("Warrior", Team.Enemy, BridgeLeft + new Vector2(0f, 1.5f));
        }

        /// <summary>Камера на лівий міст, ortho 3,5 (видно ~7 т по вертикалі).</summary>
        public static void ZoomBridge()
        {
            Camera cam = Camera.main;
            cam.orthographicSize = 3.5f;
            cam.transform.position = new Vector3(BridgeLeft.x, BridgeLeft.y, cam.transform.position.z);
        }

        /// <summary>Вбиває ліву башту ворога (DebugSpawnPanel.KillTower) — перевірка руїн і трясіння TowerView (E4-T5).</summary>
        public static void KillEnemyLeftTower()
        {
            if (!Application.isPlaying) { Debug.LogError("Stage4Visuals: спершу Play."); return; }
            Object.FindAnyObjectByType<DebugSpawnPanel>().KillTower(Team.Enemy, LaneId.Left);
            Debug.Log("Stage4Visuals.KillEnemyLeftTower: done");
        }

        /// <summary>E4-T7: 3 Воїни ворога купкою над мостом, Вогняна куля гравця в них; камера на міст; час ×0,1, щоб зловити політ і вибух.</summary>
        public static void FireballDemo()
        {
            EnsurePlaying();
            Spawn("Warrior", Team.Enemy, BridgeLeft + new Vector2(-1f, 2.5f));
            Spawn("Warrior", Team.Enemy, BridgeLeft + new Vector2(0f, 3f));
            Spawn("Warrior", Team.Enemy, BridgeLeft + new Vector2(1f, 2.5f));
            Cast("Fireball", Team.Player, BridgeLeft + new Vector2(0f, 2.8f));
            ZoomBridge();
            Time.timeScale = 0.1f;
        }

        /// <summary>E4-T7: 2 поранені Воїни гравця під мостом, Лікування в них; камера на міст; час ×0,1.</summary>
        public static void HealDemo()
        {
            EnsurePlaying();
            Unit a = Spawn("Warrior", Team.Player, BridgeLeft + new Vector2(-0.6f, -2.5f));
            Unit b = Spawn("Warrior", Team.Player, BridgeLeft + new Vector2(0.6f, -2.5f));
            a.TakeDamage(400f);
            b.TakeDamage(400f);
            Cast("Heal", Team.Player, BridgeLeft + new Vector2(0f, -2.5f));
            ZoomBridge();
            Time.timeScale = 0.1f;
        }

        /// <summary>Повертає звичайну швидкість часу.</summary>
        public static void NormalSpeed()
        {
            Time.timeScale = 1f;
        }

        private static void EnsurePlaying()
        {
            var installer = Object.FindAnyObjectByType<ArenaInstaller>();
            if (installer.Game.State != ArcaneTowers.Match.MatchState.Playing) StartNoAi();
        }

        private static void Cast(string spellAsset, Team team, Vector2 point)
        {
            var spell = AssetDatabase.LoadAssetAtPath<ArcaneTowers.Cards.SpellData>("Assets/_Game/Data/Spells/" + spellAsset + ".asset");
            Object.FindAnyObjectByType<ArenaInstaller>().Context.Spells.Cast(spell, team, point);
            Debug.Log("Stage4Visuals: " + spellAsset + " у " + point);
        }

        /// <summary>Камера як у бутстрапера (вся арена).</summary>
        public static void ZoomReset()
        {
            Camera cam = Camera.main;
            cam.orthographicSize = DefaultCamSize;
            cam.transform.position = DefaultCamPos;
        }

        private static Unit Spawn(string unitAsset, Team team, Vector2 pos)
        {
            if (!Application.isPlaying) { Debug.LogError("Stage4Visuals: спершу Play."); return null; }
            var factory = Object.FindAnyObjectByType<UnitFactory>();
            var data = AssetDatabase.LoadAssetAtPath<UnitData>(UnitsFolder + unitAsset + ".asset");
            Unit u = factory.Spawn(data, team, LaneId.Left, pos);
            Debug.Log("Stage4Visuals: " + u.name + " id=" + u.InstanceId + " at " + u.Position);
            return u;
        }
    }
}
