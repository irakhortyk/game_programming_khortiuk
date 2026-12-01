// ============================================================
// Клас: EndScreenBuilder
// Відповідальність: будує екран результату: затемнення на весь екран (перекриває кліки й HUD бою), пергаментна панель Tiny Swords (Carved_9Slides)
//   із заголовком ПЕРЕМОГА/ПОРАЗКА/НІЧИЯ і кнопками. E8-T8: три зірки над заголовком (лише перемога), рядок причини, статистика двома колонками
//   «Ви | ШІ» на синій і червоній стрічках (знищені башти, HP споруд), «Ще раз» — головна червона кнопка, «Меню» — вторинна синя; панель нижча.
//   Панель анімується у EndScreenView. Лише Editor.
// Хто викликає / від чого залежить: HudBuilder.Build. UiFactory, UiSkin, MomentsBuilder (конфеті); EndScreenView.Setup / SetupMoments / SetupStats.
// Ключові правила GDD: §10 — екран Victory/Defeat/Draw і перезапуск; §16 — новий матч без розробника; §1 — башти й HP вирішують результат за часом.
// ============================================================
using ArcaneTowers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class EndScreenBuilder
    {
        private static readonly Vector2 PanelSize = new Vector2(960f, 560f);
        private static readonly Vector2 ButtonSize = new Vector2(320f, 96f);
        private static readonly Vector2 ColumnSize = new Vector2(180f, 56f);
        private const float PlayerX = 30f, EnemyX = 240f, LabelX = -250f;   // колонки «Ви» і «ШІ», підписи рядків ліворуч (E8-T9: −50 — таблиця по центру панелі)
        private const string StarPath = "Assets/ThirdParty/Kenney_UIPack/PNG/Grey/Default/star.png";
        private static readonly Vector3[] Stars = { new Vector3(-110f, 262f, 70f), new Vector3(0f, 285f, 96f), new Vector3(110f, 262f, 70f) };   // x, y, розмір

        public static EndScreenView Build(Transform root, UiSkin skin, Vfx.FeelSettings feel = null)
        {
            RectTransform rt = UiFactory.Stretch("EndScreen", root);
            Image dim = UiFactory.Image(rt, GamePalette.Dim(0.65f), true);   // перекриває кліки по полю; E8-T5 — альфа наростає (EndScreenView)
            RectTransform panel = UiFactory.Rect("Panel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UiFactory.Sliced(panel, skin.Panel, Color.white, false);
            RectTransform[] stars = BuildStars(panel);
            TMP_Text title = UiFactory.Text(UiFactory.Centered("Title", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 165f), new Vector2(860f, 130f)),
                "НІЧИЯ", 100f, skin.HeadFont, TextAlignmentOptions.Center, GamePalette.TextDark);
            title.fontSharedMaterial = skin.HeadOutline;                // E8-T5: колір результату з обведенням чорнилом — читається на пергаменті
            TMP_Text reason = UiFactory.Head(UiFactory.Centered("Reason", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 82f), new Vector2(860f, 46f)),
                "", 32f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            Column(panel, skin, skin.RibbonBlue, "HeaderPlayer", PlayerX, "Ви");
            Column(panel, skin, skin.RibbonRed, "HeaderEnemy", EnemyX, "ШІ");
            var values = new TMP_Text[4];
            Row(panel, skin, "Towers", -45f, "Знищено споруд", out values[0], out values[1]);
            Row(panel, skin, "Hp", -100f, "HP споруд", out values[2], out values[3]);
            RectTransform buttons = UiFactory.Stretch("Buttons", panel);      // E8-T5: ряд кнопок з'являється пізніше за результат
            Button restart = LabeledButton(buttons, skin, "RestartButton", new Vector2(-190f, 32f), "Ще раз", skin.ButtonAccent, skin.ButtonAccentPressed);
            Button menu = LabeledButton(buttons, skin, "MenuButton", new Vector2(190f, 32f), "Меню", skin.ButtonNormal, skin.ButtonPressed);
            EndScreenView view = rt.gameObject.AddComponent<EndScreenView>();
            view.Setup(rt.gameObject, title, reason, restart, menu, panel);   // Setup одразу ховає екран
            view.SetupStats(values, stars);
            if (feel != null)
            {
                ConfettiView confetti = MomentsBuilder.Confetti(rt, feel);
                confetti.transform.SetSiblingIndex(panel.GetSiblingIndex());   // E8-T9: під панеллю — не перекриває текст
                view.SetupMoments(dim, buttons, confetti, feel);
            }
            return view;
        }

        // Три золоті зірки над заголовком, що виступають за верхній край панелі (як корона); з'являються лише при перемозі.
        private static RectTransform[] BuildStars(RectTransform panel)
        {
            var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(StarPath);
            var stars = new RectTransform[Stars.Length];
            for (int i = 0; i < Stars.Length; i++)
            {
                Vector3 s = Stars[i];
                stars[i] = UiFactory.Centered("Star_" + i, panel, new Vector2(0.5f, 0.5f), new Vector2(s.x, s.y), new Vector2(s.z, s.z));
                Image image = UiFactory.Image(stars[i], GamePalette.Gold, false);
                image.sprite = sprite;
                image.preserveAspect = true;
                stars[i].localScale = Vector3.zero;
            }
            return stars;
        }

        // Заголовок колонки — стрічка кольору сторони з підписом (як рахунок у лівій панелі HUD).
        private static void Column(RectTransform panel, UiSkin skin, Sprite ribbon, string name, float x, string label)
        {
            RectTransform rt = UiFactory.Centered(name, panel, new Vector2(0.5f, 0.5f), new Vector2(x, 15f), ColumnSize);
            UiFactory.Sliced(rt, ribbon, Color.white, false);
            UiFactory.RibbonText(rt, ribbon, 40f, label, 30f, skin, GamePalette.TextLight, true);
        }

        // Рядок таблиці: підпис праворуч вирівняний ліворуч від колонок, два числа під «Ви» і «ШІ».
        private static void Row(RectTransform panel, UiSkin skin, string name, float y, string label, out TMP_Text player, out TMP_Text enemy)
        {
            UiFactory.Head(UiFactory.Centered(name + "Label", panel, new Vector2(0.5f, 0.5f), new Vector2(LabelX, y), new Vector2(340f, 50f)),
                label, 32f, skin, TextAlignmentOptions.Right, GamePalette.TextDark, false);
            player = UiFactory.Head(UiFactory.Centered(name + "Player", panel, new Vector2(0.5f, 0.5f), new Vector2(PlayerX, y), new Vector2(ColumnSize.x, 50f)),
                "0", 40f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            enemy = UiFactory.Head(UiFactory.Centered(name + "Enemy", panel, new Vector2(0.5f, 0.5f), new Vector2(EnemyX, y), new Vector2(ColumnSize.x, 50f)),
                "0", 40f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
        }

        private static Button LabeledButton(RectTransform panel, UiSkin skin, string name, Vector2 pos, string label, Sprite normal, Sprite pressed)
        {
            RectTransform rt = UiFactory.Rect(name, panel, new Vector2(0.5f, 0f), pos, ButtonSize);
            Button button = UiFactory.SpriteButton(rt, normal, pressed);
            UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", rt), 20f, 14f, 20f, 8f), label, 42f, skin, TextAlignmentOptions.CenterGeoAligned,
                GamePalette.TextLight, true);
            return button;
        }
    }
}
