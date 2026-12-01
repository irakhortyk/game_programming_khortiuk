// ============================================================
// Клас: SoundEntry
// Відповідальність: один запис бібліотеки звуків: SoundId → варіанти кліпів (випадковий вибір — System.Random у AudioManager), гучність,
//   розкид висоти, скільки копій можуть звучати одночасно і мінімальна пауза між запусками (проти «кулемета» при масових подіях). Лише дані.
// Хто викликає / від чого залежить: SoundLibrary (список), SoundLibraryCreator (заповнює), AudioManager (E5-T2) читає.
// Ключові правила GDD: §10 — обмеження накладання звуків (E5-T2).
// ============================================================
using System;
using UnityEngine;

namespace ArcaneTowers.Audio
{
    [Serializable]
    public class SoundEntry
    {
        public SoundId id;
        public AudioClip[] variants;          // ≥ 1; варіант обирається випадково
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchJitter = 0.05f;   // ± частка висоти
        public int maxSimultaneous = 4;      // більше копій одночасно не запускати
        public float minInterval = 0.05f;    // с між двома запусками того самого звуку
    }
}
