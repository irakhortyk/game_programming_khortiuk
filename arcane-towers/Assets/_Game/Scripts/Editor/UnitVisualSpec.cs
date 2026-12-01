// ============================================================
// Клас: UnitVisualSpec
// Відповідальність: таблиця «юніт × команда → які спрайти/анімації, швидкість аніматора, ривок» для генерації кліпів, контролерів і префабів.
//   Рішення ASSETS.md: Воїн/Лучник = Tiny Swords Blue/Red; Голем = кліпи кам'яного аркуша з Warrior (E8-T9, StoneGolemBuilder), аніматор ×0,5; Дрон = піксельний кажан (E8-T9, PixelDroneBuilder
//   з кажана bevouliin; 2 одиночні кадри, синій і червоний),
//   атака без кадрів → ривок 0,15 тайла. Масштаб, tint і висота — НЕ тут, а в UnitData (visualScale, visualHeight, tintPlayer/Enemy, E4-T6).
// Хто викликає / від чого залежить: UnitAnimationGenerator, UnitPrefabBuilder, UnitVisualTests. Імена анімацій — зі SliceConfig (rows.animName). Лише Editor.
// Ключові правила GDD: §Р7 (комплект A), §Р9 (10 fps, pivot знизу).
// ============================================================
using ArcaneTowers.Core;

namespace ArcaneTowers.Editor
{
    public class UnitVisualSpec
    {
        public string unitAsset;        // Data/Units/<unitAsset>.asset
        public Team team;
        public string sheetPrefix;      // префікс SliceConfig (Warrior_Blue…); null — одиночні спрайти
        public string idleAnim, runAnim, attackAnim;   // animName рядків аркуша
        public string deadPrefix, deadAnim;            // аркуш і рядок смерті (Dead / Dead1)
        public string[] singleFrames;   // шляхи одиночних спрайтів (Дрон): кадри Idle = Run = Attack, Dead = перший
        public float animSpeed = 1f;    // Animator.speed (Голем 0,5 — важкий)
        public float lunge;             // > 0 — ривок при атаці (тайлів), коли кадрів атаки немає

        /// <summary>Ім'я префаба/контролера: Warrior_Player, Golem_Enemy…</summary>
        public string Name => unitAsset + "_" + team;

        public static readonly UnitVisualSpec[] All =
        {
            Knight("Warrior", Team.Player, "Warrior_Blue", "AttackSide1", 1f),
            Knight("Warrior", Team.Enemy, "Warrior_Red", "AttackSide1", 1f),
            Knight("Archer", Team.Player, "Archer_Blue", "ShootSide", 1f),
            Knight("Archer", Team.Enemy, "Archer_Red", "ShootSide", 1f),
            Knight("Golem", Team.Player, "Golem_Blue", "AttackSide1", 0.5f),   // E8-T9: кам'яний аркуш (StoneGolemBuilder)
            Knight("Golem", Team.Enemy, "Golem_Red", "AttackSide1", 0.5f),
            Knight("Spearman", Team.Player, "Spearman_Blue", "AttackSide", 1f),   // E7-T5: похідний аркуш гобліна зі списом
            Knight("Spearman", Team.Enemy, "Spearman_Red", "AttackSide", 1f),
            Bat(Team.Player),
            Bat(Team.Enemy),
        };

        private static UnitVisualSpec Knight(string unit, Team team, string sheet, string attack, float speed)
        {
            return new UnitVisualSpec
            {
                unitAsset = unit, team = team, sheetPrefix = sheet, idleAnim = "Idle", runAnim = "Run", attackAnim = attack,
                deadPrefix = "Dead", deadAnim = "Dead1", animSpeed = speed,
            };
        }

        private static UnitVisualSpec Bat(Team team)
        {
            bool player = team == Team.Player;
            string[] frames = { PixelDroneBuilder.FramePath(player, 1), PixelDroneBuilder.FramePath(player, 2) };
            return new UnitVisualSpec { unitAsset = "Drone", team = team, singleFrames = frames, lunge = 0.15f };
        }
    }
}
