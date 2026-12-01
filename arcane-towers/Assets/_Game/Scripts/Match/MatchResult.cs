// ============================================================
// Клас: MatchOutcome, SideSnapshot (файл MatchResult.cs)
// Відповідальність: результат матчу (None / PlayerWin / EnemyWin / Draw) і «зріз» стану однієї сторони для правил завершення:
//   скільки ворожих башт знищила ця сторона, сумарне HP її споруд, чи жива її фортеця. Лише дані.
// Хто викликає / від чого залежить: GameManager збирає SideSnapshot з ArenaContext; MatchRules.Evaluate читає; GameEvents.MatchEnded несе MatchOutcome.
// Ключові правила GDD: §1 — фортеця впала → кінець одразу; після 4 хв — більше знищених башт, потім більше сумарного HP споруд, інакше нічия.
// ============================================================
namespace ArcaneTowers.Match
{
    public enum MatchOutcome
    {
        None = 0,        // матч триває
        PlayerWin = 1,
        EnemyWin = 2,
        Draw = 3
    }

    public struct SideSnapshot
    {
        public int towersDestroyedByThisSide;   // лише бічні башти ворога (фортеця завершує матч одразу)
        public float totalStructureHp;          // фортеця + обидві башти цієї сторони (мертві дають 0)
        public bool fortressAlive;
    }
}
