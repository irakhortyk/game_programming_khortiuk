// ============================================================
// Клас: UiEase
// Відповідальність: три криві пом'якшення для анімацій вигляду (E8-T5): OutCubic (плавне гальмування), OutBack (перехлест ≈ 10 % і назад),
//   InCubic (розгін для зникнення). Чисті функції t ∈ [0; 1] → значення; без стану.
// Хто викликає / від чого залежить: BannerView, EndScreenView, ConfettiView, ScreenFader. Формули — стандартні (easings.net).
// Ключові правила GDD: —
// ============================================================
using UnityEngine;

namespace ArcaneTowers.UI
{
    public static class UiEase
    {
        private const float Back = 1.70158f;   // класичний коефіцієнт перехлесту easeOutBack

        /// <summary>Швидкий старт, плавне гальмування.</summary>
        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>Виліт трохи за 1 і повернення — «стрибок» появи.</summary>
        public static float OutBack(float t)
        {
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + (Back + 1f) * u * u * u + Back * u * u;
        }

        /// <summary>Повільний старт, розгін — для зникнення.</summary>
        public static float InCubic(float t)
        {
            float c = Mathf.Clamp01(t);
            return c * c * c;
        }
    }
}
