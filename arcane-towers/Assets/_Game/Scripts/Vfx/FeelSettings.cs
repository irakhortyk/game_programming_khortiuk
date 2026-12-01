// ============================================================
// Клас: FeelSettings
// Відповідальність: SO «відчуття бою» (E8-T4) — усі тривалості, амплітуди й кольори відгуків вигляду: спалах удару, поява/згасання юніта,
//   спливаючі числа, трясіння камери, привид розміщення, пульс зон, тремтіння картки при відмові. Лише дані; логіка бою їх не читає.
// Хто викликає / від чого залежить: FeelBuilder (Editor) створює Data/Vfx/FeelSettings.asset; читають SpriteFeedback, DamageNumbers, CameraShake,
//   DeployPreview, DeployZoneHighlighter, CardSlotView. Кольори за замовчуванням — з GamePalette.
// Ключові правила GDD: §10 — кожна видима зміна стану має видимий відгук ≤ 100 мс; жодних магічних чисел у коді вигляду.
// ============================================================
using ArcaneTowers.UI;
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    [CreateAssetMenu(menuName = "Arcane Towers/Feel Settings", fileName = "FeelSettings")]
    public class FeelSettings : ScriptableObject
    {
        [Header("Удар")]
        public float flashDuration = 0.1f;              // с: спалах цілі
        public Color flashColor = new Color(1f, 0.45f, 0.4f, 1f);   // множиться на спрайт — червоніє (Damage палітри)

        [Header("Юніт")]
        public float spawnPopDuration = 0.25f;          // с: масштаб 0 → 1 з перехлестом (OutBack)
        public float deathFadeDelay = 0.15f;            // с: дати анімації Dead почати
        public float deathFadeDuration = 0.3f;          // с: альфа 1 → 0 (юніт знищується через 0,5 с)

        [Header("Числа урону")]
        public float numberRise = 0.8f;                 // тайлів угору за життя
        public float numberLifetime = 0.6f;             // с
        public float numberFontSize = 9f;               // TextMeshPro 3D (E8-T7: було 7 — дрібно на траві)
        public Color numberDamageColor = new Color(1f, 0.87f, 0.45f, 1f);   // E8-T9: жовто-білий — світлий на траві зливався; обведення чорнилом лишається
        public Color numberHealColor = GamePalette.Heal;
        public int numberPoolSize = 24;                 // стільки об'єктів створюється наперед

        [Header("Трясіння камери (амплітуда в тайлах / тривалість у с)")]
        public float shakeFireball = 0.12f;
        public float shakeFireballTime = 0.2f;
        public float shakeTower = 0.3f;
        public float shakeTowerTime = 0.35f;
        public float shakeFortress = 0.6f;
        public float shakeFortressTime = 0.6f;
        public float shakeFrequency = 25f;              // Гц шуму Перліна

        [Header("Розміщення")]
        public float ghostAlpha = 0.8f;                // E8-T7: було 0,5 — привид Дрона губився на траві
        public Color ghostOutlineColor = GamePalette.PlayerLight;  // E8-T7: контур привида кольору гравця (світлий «вибілював» напівпрозорий привид)
        public float ghostOutlineWidth = 0.05f;         // тайлів (≈ 3 px на 1080p)
        public float spellRingAlpha = 0.95f;            // E8-T7: межа радіуса заклинання — чітка
        public float spellFillAlpha = 0.25f;            // заливка радіуса — легка, юнітів під нею видно
        public float markerAlphaMin = 0.45f;            // маркер цілі пульсує між min і 1
        public float markerPulseSpeed = 8f;             // рад/с
        public Color invalidColor = GamePalette.Damage;
        public float zoneAlphaMin = 0.16f;              // заливка зони пульсує між min і max (E8-T7: було 0,08…0,22)
        public float zoneAlphaMax = 0.32f;
        public float zonePulseSpeed = 3f;               // рад/с

        [Header("Відмова карти")]
        public float rejectDuration = 0.25f;            // с: картка тремтить по X
        public float rejectAmplitude = 10f;             // px UI
        public float rejectFrequency = 40f;             // рад/с

        [Header("Моменти матчу (E8-T5)")]
        public float bannerIn = 0.35f;                  // с: банер «Бій!» / «Остання хвилина» з'являється з перехлестом
        public float bannerHold = 0.8f;                 // с: тримається
        public float bannerOut = 0.25f;                 // с: зникає
        public float endDimTime = 0.25f;                // с: затемнення екрана результату наростає
        public float endDimWin = 0.82f;                 // альфа затемнення: перемога / нічия (E8-T8: було 0,55 — у лінійному кольорі UI-змішування світліше, HUD виглядав активним)
        public float endDimLoss = 0.85f;                // поразка — арена темніша
        public float endPanelIn = 0.4f;                 // с: панель результату з перехлестом
        public float endCountUp = 0.7f;                 // с: рахунок башт і HP «набігає» від нуля
        public float endButtonsDelay = 0.6f;            // с: кнопки з'являються пізніше — спершу результат
        public int confettiCount = 72;                  // E8-T8: було 48 — щільніше на початку
        public float endStarDelay = 0.18f;              // E8-T8: с між появою зірок перемоги
        public float endStarIn = 0.3f;                  // с: одна зірка з'являється з перехлестом
        public float menuUnselectedTint = 0.82f;        // E8-T8: яскравість невибраних кнопок рівня (перемикач); E8-T9: 0,7 виглядало «вимкненим»
        public float confettiLifetime = 2.4f;           // с
        public float confettiSpeed = 1100f;             // px UI/с початкова швидкість
        public float confettiGravity = 1100f;           // px UI/с²
        public float fadeTime = 0.3f;                   // с: затемнення між екранами (Грати / Ще раз / Меню)
        public float breathAmplitude = 0.04f;           // «дихання» вибраного рівня в меню (± частка масштабу)
        public float breathSpeed = 3f;                  // рад/с

        [Header("Остання хвилина (E8-T7)")]
        public float timerPulseAmplitude = 0.06f;       // стрічка таймера «б'ється» ± частка масштабу
        public float timerPulseSpeed = 6.2832f;         // рад/с — раз на секунду
    }
}
