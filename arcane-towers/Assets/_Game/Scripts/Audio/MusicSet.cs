// ============================================================
// Клас: MusicSet
// Відповідальність: ScriptableObject з треками музики (Data/Audio/MusicSet.asset): меню (тихо), бій, остання хвилина; тривалості переходів і гучність меню. Лише дані.
// Хто викликає / від чого залежить: SoundLibraryCreator.CreateOrUpdateMusicSet заповнює з Assets/ThirdParty/Music; MusicPlayer читає; CrossfadeMathTests.
// Ключові правила GDD: §10 — музика бою та остання хвилина; §Р7 — треки incompetech (CC BY 4.0).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Audio
{
    [CreateAssetMenu(menuName = "Arcane Towers/Music Set", fileName = "MusicSet")]
    public class MusicSet : ScriptableObject
    {
        public AudioClip menuTrack;        // у меню — той самий бойовий трек, але тихіше
        public AudioClip battleTrack;      // з MatchStarted
        public AudioClip finalTrack;       // з FinalMinuteStarted (Elapsed ≥ 180 с)
        public float fade = 2f;            // с: крос-фейд між треками
        public float endFade = 1f;         // с: згасання після MatchEnded
        [Range(0f, 1f)] public float menuVolume = 0.5f;
    }
}
