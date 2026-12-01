// ============================================================
// Клас: VoiceLimiter
// Відповідальність: чисте рішення «грати чи ні» для звуку: не більше maxSimultaneous активних копій одного SoundId, не частіше ніж раз на
//   minInterval для того самого SoundId, не більше TotalVoices активних голосів разом. Час передається ззовні (now, с) — без Time.* і без Unity.
// Хто викликає / від чого залежить: AudioManager (CanPlay перед запуском, OnStarted/OnFinished на старті/кінці кліпу); VoiceLimiterTests.
// Ключові правила GDD: §10 — без какофонії при масових подіях (тікет E5-T2: пул 16 голосів).
// ============================================================
using System.Collections.Generic;

namespace ArcaneTowers.Audio
{
    public class VoiceLimiter
    {
        public const int TotalVoices = 16;

        private readonly Dictionary<SoundId, int> _active = new Dictionary<SoundId, int>();
        private readonly Dictionary<SoundId, float> _lastStart = new Dictionary<SoundId, float>();
        private int _totalActive;

        /// <summary>Скільки голосів зайнято зараз (усі звуки).</summary>
        public int ActiveTotal => _totalActive;

        /// <summary>Чи всі TotalVoices голосів зайняті.</summary>
        public bool IsFull => _totalActive >= TotalVoices;

        /// <summary>Скільки копій цього звуку звучить зараз.</summary>
        public int Active(SoundId id)
        {
            return _active.TryGetValue(id, out int n) ? n : 0;
        }

        /// <summary>true, якщо звук можна запустити в момент now: є вільний голос, копій id менше за max, від попереднього запуску id минуло ≥ minInterval.</summary>
        public bool CanPlay(SoundId id, int maxSimultaneous, float minInterval, float now)
        {
            if (IsFull) return false;
            if (Active(id) >= maxSimultaneous) return false;
            if (_lastStart.TryGetValue(id, out float last) && now - last < minInterval) return false;
            return true;
        }

        /// <summary>Звук запущено: зайняти голос і запам'ятати час.</summary>
        public void OnStarted(SoundId id, float now)
        {
            _active[id] = Active(id) + 1;
            _lastStart[id] = now;
            _totalActive++;
        }

        /// <summary>Звук дограв або перерваний: звільнити голос.</summary>
        public void OnFinished(SoundId id)
        {
            int n = Active(id);
            if (n > 0)
            {
                _active[id] = n - 1;
                _totalActive--;
            }
        }
    }
}
