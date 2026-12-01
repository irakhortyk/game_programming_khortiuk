// ============================================================
// Клас: VolumeMath
// Відповідальність: переведення лінійної гучності повзунка (0…1) у децибели мікшера (20·log10) і назад; 0 → −80 дБ (тиша в AudioMixer).
// Хто викликає / від чого залежить: VolumeSettingsView (повзунки → AudioMixer.SetFloat); CrossfadeMathTests. Без Unity-об'єктів.
// Ключові правила GDD: §10 — керування гучністю музики та ефектів.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Audio
{
    public static class VolumeMath
    {
        public const float SilenceDb = -80f;     // нижня межа гучності групи мікшера
        private const float MinLinear = 0.0001f;

        /// <summary>0…1 → дБ: 1 → 0 дБ, 0,5 → ≈ −6 дБ, 0 → −80 дБ.</summary>
        public static float LinearToDecibels(float linear)
        {
            if (linear <= MinLinear) return SilenceDb;
            return Mathf.Log10(Mathf.Min(linear, 1f)) * 20f;
        }

        /// <summary>дБ → 0…1 (обернена функція).</summary>
        public static float DecibelsToLinear(float db)
        {
            if (db <= SilenceDb) return 0f;
            return Mathf.Pow(10f, db / 20f);
        }
    }
}
