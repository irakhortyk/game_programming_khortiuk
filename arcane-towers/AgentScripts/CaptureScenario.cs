// ============================================================
// Клас: CaptureScenario
// Відповідальність: керує матчем у Play для однакових кадрів «до/після» етапу 8 (E8-T1, E8-T6): Start — рівень «Нормально» + «Грати»,
//   ×3 швидкість і військо гравця на обох дорогах; Busy — фаєрбол по лівій ворожій башті + руйнування правої (ефекти в кадрі);
//   End — руйнування ворожої фортеці → екран ПЕРЕМОГА. Скріншоти робить агент командою `capture game_view` між викликами.
// Хто викликає / від чого залежить: агент у Play: `unity command script run --file AgentScripts/CaptureScenario.cs --entry ArcaneTowers.AgentScripts.CaptureScenario.Start`
//   (далі `.Busy`, `.End`). FindAnyObjectByType дозволено (агент-скрипт). У сцену нічого не записує.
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
    public static class CaptureScenario
    {
        private const string Units = "Assets/_Game/Data/Units/";

        /// <summary>Меню → «Нормально» → «Грати»; timeScale 3; по Воїну, Лучнику й Голему гравця на кожну дорогу.</summary>
        public static void Start()
        {
            var ui = Object.FindAnyObjectByType<UIManager>();
            ui.StartPanel.LevelButton(1).onClick.Invoke();
            ui.StartPanel.PlayButton.onClick.Invoke();
            Time.timeScale = 3f;
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            string[] names = { "Warrior", "Archer", "Golem" };
            for (int i = 0; i < names.Length; i++)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>(Units + names[i] + ".asset");
                ctx.Factory.Spawn(data, Team.Player, LaneId.Left, new Vector2(ctx.Config.leftLaneX, -9f + i));
                ctx.Factory.Spawn(data, Team.Player, LaneId.Right, new Vector2(ctx.Config.rightLaneX, -9f + i));
            }
            Debug.Log("CaptureScenario.Start: match Playing, timeScale 3, 6 player units");
        }

        /// <summary>Фаєрбол гравця по лівій ворожій башті і миттєве руйнування правої — вибух, дим, руїни в одному кадрі.</summary>
        public static void Busy()
        {
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            var fireball = AssetDatabase.LoadAssetAtPath<SpellData>("Assets/_Game/Data/Spells/Fireball.asset");
            ctx.Spells.Cast(fireball, Team.Player, ctx.GetTower(Team.Enemy, LaneId.Left).Position);
            ctx.GetTower(Team.Enemy, LaneId.Right).TakeDamage(100000f);
            Time.timeScale = 1f;
            Debug.Log("CaptureScenario.Busy: fireball cast, enemy right tower destroyed");
        }

        /// <summary>Руйнування ворожої фортеці → MatchEnded(PlayerWin) → екран результату.</summary>
        public static void End()
        {
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            ctx.GetFortress(Team.Enemy).TakeDamage(100000f);
            Time.timeScale = 1f;
            Debug.Log("CaptureScenario.End: enemy fortress destroyed");
        }
    }
}
