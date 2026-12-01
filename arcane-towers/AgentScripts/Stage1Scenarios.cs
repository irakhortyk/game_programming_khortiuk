// ============================================================
// Клас: Stage1Scenarios
// Відповідальність: сценарії перевірки етапів 1–2 у Play: TowerPush — 3 Воїни гравця ліворуч на швидкості ×4; Duel — по Воїну з кожного боку на лівій дорозі;
//   AllTroops (E2-T4) — Дрон гравця ліворуч назустріч Воїну ворога (той його ігнорує), Воїн + 2 Лучники + Голем гравця праворуч.
// Хто викликає / від чого залежить: агент: Play → `unity command script run --file AgentScripts/Stage1Scenarios.cs --entry ArcaneTowers.AgentScripts.Stage1Scenarios.TowerPush`
//   (або `.Duel`, `.AllTroops`). Використовує DebugSpawnPanel і UnitFactory на Systems; FindFirstObjectByType дозволено (агент-скрипт).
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
    public static class Stage1Scenarios
    {
        private const string WarriorPath = "Assets/_Game/Data/Units/Warrior.asset";
        private const string CardsFolder = "Assets/_Game/Data/Cards/";
        private static readonly Vector2 PushBase = new Vector2(-5.5f, -14f);
        private static readonly Vector2[] PushOffsets = { new Vector2(0f, 0f), new Vector2(-1f, -0.5f), new Vector2(1f, -0.5f) };

        /// <summary>3 Воїни гравця на лівій дорозі, Time.timeScale = 4.</summary>
        public static void TowerPush()
        {
            DebugSpawnPanel panel = Panel();
            if (panel == null)
            {
                return;
            }
            UnitFactory factory = panel.GetComponent<UnitFactory>();
            UnitData warrior = AssetDatabase.LoadAssetAtPath<UnitData>(WarriorPath);
            for (int i = 0; i < PushOffsets.Length; i++)
            {
                Unit u = factory.Spawn(warrior, Team.Player, LaneId.Left, PushBase + PushOffsets[i]);
                Debug.Log("Stage1Scenarios.TowerPush: " + u.name + " id=" + u.InstanceId + " at " + u.Position);
            }
            Time.timeScale = 4f;
        }

        /// <summary>Воїн гравця і Воїн ворога на лівій дорозі — зустрінуться на мосту.</summary>
        public static void Duel()
        {
            DebugSpawnPanel panel = Panel();
            if (panel == null)
            {
                return;
            }
            Unit p = panel.Spawn(Team.Player, LaneId.Left);
            Unit e = panel.Spawn(Team.Enemy, LaneId.Left);
            Debug.Log("Stage1Scenarios.Duel: " + p.name + " at " + p.Position + " vs " + e.name + " at " + e.Position);
        }

        /// <summary>Усі 4 типи військ гравця (через картки SpawnCard) + Воїн ворога, який іде назустріч Дрону. Time.timeScale = 1.</summary>
        public static void AllTroops()
        {
            DebugSpawnPanel panel = Panel();
            if (panel == null)
            {
                return;
            }
            UnitFactory factory = panel.GetComponent<UnitFactory>();
            SpawnCard(factory, "Drone", LaneId.Left, new Vector2(-5.5f, -8f));      // 1,5 т/с → на річці через ~5,3 с
            SpawnCard(factory, "Warrior", LaneId.Right, new Vector2(5.5f, -14f));
            SpawnCard(factory, "Archer", LaneId.Right, new Vector2(5.5f, -15f));    // ×2 з розкидом 0,6
            SpawnCard(factory, "Golem", LaneId.Right, new Vector2(5.5f, -12.5f));
            UnitData warrior = AssetDatabase.LoadAssetAtPath<UnitData>(WarriorPath);
            Unit e = factory.Spawn(warrior, Team.Enemy, LaneId.Left, new Vector2(-5.5f, 5f));   // 1 т/с → на річці через ~5 с
            Debug.Log("Stage1Scenarios.AllTroops: enemy " + e.name + " id=" + e.InstanceId + " at " + e.Position);
            Time.timeScale = 1f;
        }

        private static void SpawnCard(UnitFactory factory, string card, LaneId lane, Vector2 pos)
        {
            CardData data = AssetDatabase.LoadAssetAtPath<CardData>(CardsFolder + card + ".asset");
            Unit[] units = factory.SpawnCard(data, Team.Player, lane, pos);
            Debug.Log("Stage1Scenarios.AllTroops: " + data.cardId + " x" + units.Length + " at " + pos);
        }

        private static DebugSpawnPanel Panel()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("Stage1Scenarios: спершу запусти Play.");
                return null;
            }
            return Object.FindFirstObjectByType<DebugSpawnPanel>();
        }
    }
}
