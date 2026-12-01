// ============================================================
// Клас: MomentsBuilder
// Відповідальність: «моменти» матчу в uGUI (E8-T5): банер на стрічці Tiny Swords (BannerView — «Бій!», «Остання хвилина»), повноекранне
//   затемнення переходів (ScreenFader, останній елемент Canvas — поверх усього), конфеті перемоги (ConfettiView — шматочки кольорів палітри).
// Хто викликає / від чого залежить: HudBuilder (банери, затемнення), EndScreenBuilder (конфеті). UiFactory, UiSkin, GamePalette, FeelSettings. Лише Editor.
// Ключові правила GDD: §10 — старт, остання хвилина й перемога — помітні події; плавні переходи.
// ============================================================
using ArcaneTowers.UI;
using ArcaneTowers.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class MomentsBuilder
    {
        // Рецензія v1.2 (P2-1): три форми шматочків (смужка, поперечна смужка, квадрат) — однакові прямокутники виглядали як сітка.
        private static readonly Vector2[] PieceSizes = { new Vector2(18f, 28f), new Vector2(26f, 14f), new Vector2(16f, 16f) };
        private static readonly Color[] ConfettiColors =
        {
            GamePalette.Gold, GamePalette.PlayerLight, GamePalette.Enemy, GamePalette.Foam, GamePalette.Heal, GamePalette.Energy
        };

        /// <summary>Банер: стрічка ribbon із текстом (Russo One з обведенням), центр у pos відносно центру батька; схований до Play.</summary>
        public static BannerView Banner(Transform parent, UiSkin skin, string name, Sprite ribbon, Vector2 pos, Vector2 size, float fontSize, FeelSettings feel)
        {
            RectTransform root = UiFactory.Stretch(name, parent);
            RectTransform body = UiFactory.Centered("Body", root, new Vector2(0.5f, 0.5f), pos, size);
            UiFactory.Sliced(body, ribbon, Color.white, false);
            TMP_Text text = UiFactory.RibbonText(body, ribbon, 70f, "", fontSize, skin, GamePalette.TextLight, true);   // E8-T9: по центру смуги
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * 0.5f;
            BannerView view = root.gameObject.AddComponent<BannerView>();
            view.Setup(body, text, feel);
            return view;
        }

        /// <summary>Затемнення переходів на весь Canvas; викликати останнім, щоб воно було поверх меню й результату.</summary>
        public static ScreenFader Fader(Transform canvas, FeelSettings feel)
        {
            RectTransform rt = UiFactory.Stretch("ScreenFader", canvas);
            Image image = UiFactory.Image(rt, GamePalette.Ink, true);
            ScreenFader fader = rt.gameObject.AddComponent<ScreenFader>();
            fader.Setup(image, feel);
            return fader;
        }

        /// <summary>Конфеті: feel.confettiCount шматочків у центрі батька (сховані до Burst).</summary>
        public static ConfettiView Confetti(Transform parent, FeelSettings feel)
        {
            RectTransform root = UiFactory.Centered("Confetti", parent, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var pieces = new Image[feel.confettiCount];
            for (int i = 0; i < pieces.Length; i++)
            {
                RectTransform piece = UiFactory.Centered("Piece_" + i, root, new Vector2(0.5f, 0.5f), Vector2.zero, PieceSizes[i % PieceSizes.Length]);
                pieces[i] = UiFactory.Image(piece, ConfettiColors[i % ConfettiColors.Length], false);
            }
            ConfettiView view = root.gameObject.AddComponent<ConfettiView>();
            view.Setup(pieces, feel);
            return view;
        }
    }
}
