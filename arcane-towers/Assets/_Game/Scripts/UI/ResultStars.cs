// ============================================================
// Клас: ResultStars
// Відповідальність: три зірки над заголовком екрана результату (E8-T9): скільки зароблено (як «корони»: зруйнована ворожа фортеця = 3,
//   інакше — кількість знищених гравцем башт), фарбування (зароблені — золото, решта — темні) і поява по черзі з перехлестом. Лише вигляд.
// Хто викликає / від чого залежить: EndScreenView (Show / LateUpdate). SideSnapshot, GamePalette, UiEase, FeelSettings.
// Ключові правила GDD: §1 — башти й фортеця вирішують результат.
// ============================================================
using ArcaneTowers.Match;
using ArcaneTowers.Vfx;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public static class ResultStars
    {
        public const int Max = 3;

        /// <summary>Зароблені зірки гравця: зруйнована ворожа фортеця = 3, інакше знищені башти (не більше 3).</summary>
        public static int Earned(SideSnapshot player, SideSnapshot enemy)
        {
            return !enemy.fortressAlive ? Max : Mathf.Min(Max, player.towersDestroyedByThisSide);
        }

        /// <summary>Перші earned зірок — золоті, решта — темні.</summary>
        public static void Paint(RectTransform[] stars, int earned)
        {
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++)
            {
                Image img = stars[i].GetComponent<Image>();
                if (img != null) img.color = i < earned ? GamePalette.Gold : GamePalette.Dim(0.35f);
            }
        }

        /// <summary>Зірка i з'являється з перехлестом через i × endStarDelay після t = 0; без FeelSettings при t ≥ 1 — усі одразу.</summary>
        public static void Animate(RectTransform[] stars, float t, FeelSettings feel)
        {
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++)
            {
                float local = feel == null ? t : (t - i * feel.endStarDelay) / feel.endStarIn;
                stars[i].localScale = Vector3.one * (local <= 0f ? 0f : UiEase.OutBack(local));
            }
        }

        /// <summary>Коли закінчиться поява останньої зірки (с від початку моменту).</summary>
        public static float EndTime(RectTransform[] stars, FeelSettings feel)
        {
            return feel.endPanelIn + feel.endStarIn + (stars == null ? 0 : stars.Length) * feel.endStarDelay;
        }
    }
}
