// ============================================================
// Клас: MatchState
// Відповідальність: стан матчу: Ready (до StartMatch), Playing (таймер іде, BattleLoop крокує), Ended (результат відомий, логіка стоїть).
// Хто викликає / від чого залежить: GameManager.State; BattleLoop.Update крокує лише при Playing; HUD/меню читають.
// Ключові правила GDD: §1 — матч 4:00; після завершення бій зупиняється.
// ============================================================
namespace ArcaneTowers.Match
{
    public enum MatchState
    {
        Ready = 0,
        Playing = 1,
        Ended = 2
    }
}
