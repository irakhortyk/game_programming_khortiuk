// ============================================================
// Клас: SpawnTest
// Відповідальність: тимчасовий скрипт E1-T6/E1-T7 — у Play спавнить Воїна гравця на лівій дорозі через UnitFactory.
// Хто викликає / від чого залежить: агент: Play → `unity command script run --file AgentScripts/SpawnTest.cs --entry ArcaneTowers.AgentScripts.SpawnTest.Run`.
//   Шукає ArenaInstaller через FindFirstObjectByType — дозволено, бо це агент-скрипт, а не ігрова логіка.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class SpawnTest
    {
        private const string WarriorPath = "Assets/_Game/Data/Units/Warrior.asset";
        private static readonly Vector2 SpawnPos = new Vector2(-5.5f, -14f);

        /// <summary>Створює Воїна гравця у (−5,5; −14) на лівій дорозі.</summary>
        public static void Run()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("SpawnTest: спершу запусти Play.");
                return;
            }
            ArenaInstaller installer = Object.FindFirstObjectByType<ArenaInstaller>();
            UnitFactory factory = installer.GetComponent<UnitFactory>();
            UnitData data = AssetDatabase.LoadAssetAtPath<UnitData>(WarriorPath);
            Unit unit = factory.Spawn(data, Team.Player, LaneId.Left, SpawnPos);
            Debug.Log("SpawnTest: " + data.displayName + " at " + unit.Position + " state=" + unit.State + " id=" + unit.InstanceId);
        }
    }
}
