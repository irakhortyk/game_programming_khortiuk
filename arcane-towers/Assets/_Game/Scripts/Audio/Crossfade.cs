// ============================================================
// Клас: Crossfade
// Відповідальність: чиста математика рівновагового крос-фейду: при t ∈ [0; 1] гучність старого треку cos(t·π/2), нового — sin(t·π/2);
//   cos² + sin² = 1, тому сумарна гучність посередині переходу не провалюється і не роздувається (на відміну від лінійного 1−t / t).
// Хто викликає / від чого залежить: MusicPlayer.LateUpdate; CrossfadeMathTests. Без стану й без Unity-об'єктів.
// Ключові правила GDD: §10 (додатково) — динамічна музика в останню хвилину з плавним переходом.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Audio
{
    public static class Crossfade
    {
        /// <summary>Гучності старого (згасає) і нового (наростає) треків для прогресу t ∈ [0; 1].</summary>
        public static void Volumes(float t, out float fadingOut, out float fadingIn)
        {
            t = Mathf.Clamp01(t);
            fadingOut = Mathf.Max(0f, Mathf.Cos(t * Mathf.PI * 0.5f));   // cos(π/2) у float ≈ −4e−8 — гучність не буває від'ємною
            fadingIn = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 0.5f));
        }
    }
}
