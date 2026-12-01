// ============================================================
// Клас: MatchSettings
// Відповідальність: статичний вибір перед матчем, що переживає перезавантаження сцени: профіль ШІ (рівень) і чи використовувати ScoreBrain.
//   null — профіль ще не вибрано (показати стартове меню).
// Хто викликає / від чого залежить: UIManager (меню «Грати», «Меню»), ArenaInstaller.Start (Restart того ж рівня → StartMatchWith(SelectedProfile)).
// Ключові правила GDD: рівні складності ШІ (додаткові бали); «новий матч без втручання розробника».
// ============================================================
using ArcaneTowers.AI;

namespace ArcaneTowers.Match
{
    public static class MatchSettings
    {
        /// <summary>Вибраний рівень; null — ще не вибрано.</summary>
        public static AIProfile SelectedProfile { get; private set; }

        /// <summary>ScoreBrain (покращений) чи RandomBrain (базовий); береться з профілю при Select.</summary>
        public static bool UseScoreBrain { get; set; }

        public static void Select(AIProfile profile)
        {
            SelectedProfile = profile;
            UseScoreBrain = profile != null && profile.useScoreBrain;
        }

        /// <summary>Повернутися в меню: наступний Start сцени покаже StartPanel.</summary>
        public static void Clear()
        {
            SelectedProfile = null;
            UseScoreBrain = false;
        }
    }
}
