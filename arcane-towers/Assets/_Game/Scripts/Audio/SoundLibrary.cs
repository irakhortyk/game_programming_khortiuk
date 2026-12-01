// ============================================================
// Клас: SoundLibrary
// Відповідальність: ScriptableObject-довідник звуків (Data/Audio/SoundLibrary.asset): записи SoundEntry для кожного SoundId. Пошук запису — лінійний
//   по списку (16 елементів). Музика — в окремому MusicSet. Лише дані.
// Хто викликає / від чого залежить: SoundLibraryCreator заповнює з Kenney-паків; AudioManager (E5-T2) читає; SoundLibraryTests.
// Ключові правила GDD: §10 — звук і музика; §Р7 — Kenney (CC0), incompetech (CC BY 4.0).
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Audio
{
    [CreateAssetMenu(menuName = "Arcane Towers/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        public List<SoundEntry> entries = new List<SoundEntry>();   // музика — окремо в MusicSet (E5-T3)

        /// <summary>Запис для події або null, якщо його немає.</summary>
        public SoundEntry Get(SoundId id)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].id == id) return entries[i];
            return null;
        }

        /// <summary>Чи є для події хоча б один кліп.</summary>
        public bool HasClips(SoundId id)
        {
            SoundEntry e = Get(id);
            if (e == null || e.variants == null) return false;
            for (int i = 0; i < e.variants.Length; i++)
                if (e.variants[i] != null) return true;
            return false;
        }
    }
}
