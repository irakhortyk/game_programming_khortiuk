// ============================================================
// Клас: GameVersion
// Відповідальність: єдине місце, де зберігається версія гри (рядок для UI, логів і тестів).
// Хто викликає / від чого залежить: SanityTests (E0-T2); пізніше HUD і стартове меню. Залежностей немає.
// Ключові правила GDD: —
// ============================================================
namespace ArcaneTowers.Core
{
    /// <summary>Версія гри. Змінюється вручну на віхах (див. docs/tickets/README.md).</summary>
    public static class GameVersion
    {
        /// <summary>Поточна версія у форматі major.minor.patch.</summary>
        public const string Version = "0.0.1";
    }
}
