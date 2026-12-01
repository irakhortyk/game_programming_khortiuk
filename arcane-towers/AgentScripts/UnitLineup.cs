// ============================================================
// Клас: UnitLineup
// Відповідальність: сценарії перевірки вигляду юнітів (E4-T6) у Play: Lineup — усі 8 префабів у ряд (гравець ліворуч, ворог праворуч) без старту матчу,
//   тому вони стоять і лише анімуються (idle); камера на ряд. Battle — матч без ШІ, 4 типи гравця знизу правої дороги і 4 типи ворога зверху
//   назустріч, камера на середину правої дороги.
// Хто викликає / від чого залежить: агент: Play → `unity command script run --file AgentScripts/UnitLineup.cs --entry ArcaneTowers.AgentScripts.UnitLineup.Lineup`
//   (або `.Battle`). FindAnyObjectByType дозволено (агент-скрипт). У сцену нічого не записує.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class UnitLineup
    {
        private const string UnitsFolder = "Assets/_Game/Data/Units/";
        private const string CardsFolder = "Assets/_Game/Data/Cards/";
        private static readonly string[] Units = { "Warrior", "Archer", "Golem", "Drone" };
        private const float LineupY = -3.5f;

        /// <summary>8 юнітів у ряд на y = −3,5 (гравець x = −7…−1, ворог x = 1…7), матч не стартує → стоять. Камера (0; −2,5), ortho 4,2.</summary>
        public static void Lineup()
        {
            if (!Ready()) return;
            Object.FindAnyObjectByType<UIManager>().StartPanel.Hide();
            var factory = Object.FindAnyObjectByType<UnitFactory>();
            for (int i = 0; i < Units.Length; i++)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>(UnitsFolder + Units[i] + ".asset");
                factory.Spawn(data, Team.Player, LaneId.Left, new Vector2(-7f + i * 2f, LineupY));
                factory.Spawn(data, Team.Enemy, LaneId.Right, new Vector2(1f + i * 2f, LineupY));
            }
            Camera cam = Camera.main;
            cam.orthographicSize = 4.2f;
            cam.transform.position = new Vector3(0f, LineupY + 1f, cam.transform.position.z);
            Debug.Log("UnitLineup.Lineup: 8 юнітів, матч не запущено (стоять)");
        }

        /// <summary>Матч без ШІ: 4 карти гравця на правій дорозі знизу, 4 карти ворога зверху. Камера на (5,5; 0), ortho 5.</summary>
        public static void Battle()
        {
            if (!Ready()) return;
            Application.runInBackground = true;
            var installer = Object.FindAnyObjectByType<ArenaInstaller>();
            installer.Game.StartMatch();
            Object.FindAnyObjectByType<UIManager>().StartPanel.Hide();
            var factory = Object.FindAnyObjectByType<UnitFactory>();
            for (int i = 0; i < Units.Length; i++)
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>(CardsFolder + Units[i] + ".asset");
                factory.SpawnCard(card, Team.Player, LaneId.Right, new Vector2(5.5f, -12f - i * 1.2f));
                factory.SpawnCard(card, Team.Enemy, LaneId.Right, new Vector2(5.5f, 12f + i * 1.2f));
            }
            Camera cam = Camera.main;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(5.5f, 0f, cam.transform.position.z);
            Debug.Log("UnitLineup.Battle: 2 × 4 карти на правій дорозі, state=" + installer.Game.State);
        }

        private static bool Ready()
        {
            if (Application.isPlaying) return true;
            Debug.LogError("UnitLineup: спершу Play.");
            return false;
        }
    }
}
