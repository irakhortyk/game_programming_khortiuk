// ============================================================
// Клас: SoundId
// Відповідальність: перелік ігрових звукових подій (enum) — ключ у SoundLibrary. Нова подія = новий елемент + запис у бібліотеці, без правки логіки.
// Хто викликає / від чого залежить: SoundLibrary (записи), AudioManager (E5-T2: подія GameEvents → SoundId → кліп), UIManager (UiClick/Denied).
// Ключові правила GDD: §10 — звуки пострілів, влучань, заклинань, руйнування, карт, UI; джингли Victory/Defeat/Draw.
// ============================================================
namespace ArcaneTowers.Audio
{
    public enum SoundId
    {
        CardPlayed = 0,
        Deploy = 1,
        MeleeHit = 2,
        ArrowShot = 3,
        ArrowHit = 4,
        FireballCast = 5,
        FireballExplode = 6,
        Heal = 7,
        TowerShot = 8,
        TowerDestroyed = 9,
        UnitDeath = 10,
        UiClick = 11,
        Victory = 12,
        Defeat = 13,
        Draw = 14,
        Denied = 15,
    }
}
