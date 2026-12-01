// ============================================================
// Клас: Team / TeamUtil
// Відповідальність: сторона бою (гравець або ворог) і дві допоміжні функції: протилежна команда й напрямок «уперед» по осі Y.
// Хто викликає / від чого залежить: усі ігрові компоненти (юніти, споруди, ШІ, UI). Залежностей немає.
// Ключові правила GDD: §Р4 — гравець знизу (y < 0), ворог зверху; «уперед» для гравця +Y, для ворога −Y.
// ============================================================
namespace ArcaneTowers.Core
{
    public enum Team
    {
        Player = 0,
        Enemy = 1
    }

    public static class TeamUtil
    {
        /// <summary>Протилежна команда.</summary>
        public static Team Opposite(Team team)
        {
            return team == Team.Player ? Team.Enemy : Team.Player;
        }

        /// <summary>Напрямок руху «до ворога» по осі Y: гравець +1, ворог −1.</summary>
        public static float ForwardY(Team team)
        {
            return team == Team.Player ? 1f : -1f;
        }
    }
}
