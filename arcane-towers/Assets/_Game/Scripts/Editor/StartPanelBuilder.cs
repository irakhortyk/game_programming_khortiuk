// ============================================================
// Клас: StartPanelBuilder
// Відповідальність: будує стартове меню в стилі гри: затемнення, пергаментна панель Tiny Swords із назвою гри, ряд кнопок рівнів (Button_Blue_9Slides,
//   назви з AIProfile.displayName, рамка вибраного — ShapeSprites.CardFrame із заокругленими кутами, E8-T8), повзунки «Музика» і «Звуки»
//   (VolumeSettingsView, E5-T3) і червона кнопка «Грати». E8-T8: рівні відступи між блоками, підзаголовок Russo One, більша «Грати»,
//   доріжка повзунків — темне дерево. Лише Editor.
// Хто викликає / від чого залежить: HudBuilder.Build → Build(root, skin, levelNames, mixer, out volume). UiFactory, UiSkin; StartPanelView.Setup(root, buttons, highlights, play).
// Ключові правила GDD: §15 — рівні складності як дані; §16 — старт матчу без розробника; §10 — гучність музики та ефектів.
// ============================================================
using ArcaneTowers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class StartPanelBuilder
    {
        private const string Title = "Arcane Towers";
        private static readonly Vector2 PanelSize = new Vector2(1100f, 760f);   // E8-T8: було 660 — заголовок і кнопки стояли впритул
        private static readonly Vector2 LevelSize = new Vector2(270f, 96f);
        private static readonly Vector2 PlaySize = new Vector2(414f, 126f);     // E8-T8: ×1,15 — головна дія меню
        private static readonly Vector2 SliderSize = new Vector2(300f, 28f);
        private const float LevelGap = 24f;
        private const float FrameOverhang = 6f;
        private const float SlidersY = -88f;       // ряд повзунків між рівнями й «Грати» (E8-T5: нижче — під кнопками рівнів підписи)
        private const float SubtitleY = 158f, LevelsY = 72f, TaglineY = 6f, PlayBottom = 104f;   // E8-T8: центри блоків від центру панелі
        private static readonly Vector2 LogoSize = new Vector2(760f, 136f);
        private static readonly Vector2 CastleSize = new Vector2(150f, 120f);
        private const string Castles = "Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Buildings/Castle/Castle_";
        private const float SliderHandle = 30f;
        private static readonly Vector2 CardsSize = new Vector2(230f, 88f);
        private const float CardsX = 360f;         // центр кнопки «Карти» від центру панелі
        private static readonly Vector2 SliderHandleSize = new Vector2(16f, 40f);

        /// <summary>StartPanel з кнопками рівнів у порядку levelNames і повзунками гучності.</summary>
        public static StartPanelView Build(Transform root, UiSkin skin, string[] levelNames, string[] taglines, AudioMixer mixer, Vfx.FeelSettings feel,
            out VolumeSettingsView volume)
        {
            RectTransform rt = UiFactory.Stretch("StartPanel", root);
            UiFactory.Image(rt, GamePalette.Dim(0.75f), true);         // E8-T8: було 0,65 — арена й HP-бари конкурували з панеллю
            RectTransform panel = UiFactory.Rect("Panel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            UiFactory.Sliced(panel, skin.Panel, Color.white, false);
            BuildLogo(panel, skin);
            UiFactory.Head(UiFactory.Rect("Subtitle", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, SubtitleY), new Vector2(900f, 50f)),
                "Оберіть рівень противника", 34f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);   // E8-T8: Comfortaa був блідий
            var buttons = new Button[levelNames.Length];
            var highlights = new Image[levelNames.Length];
            float rowWidth = levelNames.Length * LevelSize.x + (levelNames.Length - 1) * LevelGap;
            for (int i = 0; i < levelNames.Length; i++)
            {
                float x = -rowWidth * 0.5f + LevelSize.x * 0.5f + i * (LevelSize.x + LevelGap);
                RectTransform b = UiFactory.Rect("Level_" + i, panel, new Vector2(0.5f, 0.5f), new Vector2(x, LevelsY), LevelSize);
                buttons[i] = UiFactory.SpriteButton(b, skin.ButtonNormal, skin.ButtonPressed);
                TMP_Text label = UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", b), 20f, 14f, 20f, 8f), levelNames[i], 36f, skin,
                    TextAlignmentOptions.CenterGeoAligned, GamePalette.TextLight, true);
                label.enableAutoSizing = true;            // «Нормально» не виходить за бортик кнопки
                label.fontSizeMin = 22f;
                label.fontSizeMax = 36f;
                RectTransform frameRt = UiFactory.Stretch("Frame", b);
                frameRt.offsetMin = new Vector2(-FrameOverhang, -FrameOverhang);
                frameRt.offsetMax = new Vector2(FrameOverhang, FrameOverhang);
                highlights[i] = UiFactory.Sliced(frameRt, ShapeSprites.CardFrame(), GamePalette.Gold, false);
                highlights[i].fillCenter = false;   // лише бортик, напис кнопки видимий
                highlights[i].enabled = false;
                if (taglines != null && i < taglines.Length)   // E8-T5: словами — чим рівні відрізняються
                {
                    UiFactory.Head(UiFactory.Centered("Tagline_" + i, panel, new Vector2(0.5f, 0.5f), new Vector2(x, TaglineY), new Vector2(LevelSize.x + 20f, 34f)),
                        taglines[i], 26f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);   // E8-T9: Russo One — у меню один шрифт; рецензія v1.2: темніше й більше — читається на 720p
                }
            }
            volume = BuildVolume(panel, skin, mixer);
            RectTransform playRt = UiFactory.Rect("PlayButton", panel, new Vector2(0.5f, 0f), new Vector2(0f, PlayBottom), PlaySize);
            Button play = UiFactory.SpriteButton(playRt, skin.ButtonAccent, skin.ButtonAccentPressed);
            UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", playRt), 20f, 16f, 20f, 8f), "Грати", 58f, skin, TextAlignmentOptions.CenterGeoAligned,
                GamePalette.TextLight, true);
            // Рецензія v1.2 (P1-3): один рядок «як грати» — гра не має навчання.
            UiFactory.Head(UiFactory.Centered("HowToPlay", panel, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(1000f, 36f)),
                "Оберіть карту й клацніть на своїй половині поля. ПКМ або Esc — скасувати", 24f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            // Кнопка «Карти» праворуч від «Грати» — сторінка з характеристиками всіх карт (CardsPanelBuilder; сторінку підставляє HudBuilder).
            RectTransform cardsRt = UiFactory.Rect("CardsButton", panel, new Vector2(0.5f, 0f), new Vector2(CardsX, PlayBottom + (PlaySize.y - CardsSize.y) * 0.5f), CardsSize);
            Button cards = UiFactory.SpriteButton(cardsRt, skin.ButtonNormal, skin.ButtonPressed);
            UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", cardsRt), 14f, 12f, 14f, 6f), "Карти", 38f, skin, TextAlignmentOptions.CenterGeoAligned,
                GamePalette.TextLight, true);
            StartPanelView view = rt.gameObject.AddComponent<StartPanelView>();
            view.SetupCards(cards, null);
            view.Setup(rt.gameObject, buttons, highlights, play);     // Setup ховає панель; показує UIManager, якщо рівень не вибрано
            view.SetupFeel(feel);
            return view;
        }

        // E8-T5: логотип — назва на жовтій стрічці Tiny Swords між синім і червоним замками (дві сторони бою).
        private static void BuildLogo(RectTransform panel, UiSkin skin)
        {
            RectTransform ribbon = UiFactory.Centered("Logo", panel, new Vector2(0.5f, 1f), new Vector2(0f, -100f), LogoSize);
            UiFactory.Sliced(ribbon, skin.Ribbon, Color.white, false);
            TMP_Text title = UiFactory.RibbonText(ribbon, skin.Ribbon, 70f, Title, 72f, skin, GamePalette.TextDark, false);   // E8-T9: по центру смуги
            title.textWrappingMode = TextWrappingModes.NoWrap;   // назва — один рядок
            title.enableAutoSizing = true;
            title.fontSizeMin = 40f;
            title.fontSizeMax = 72f;
            Castle(panel, "CastleBlue", Castles + "Blue.png", -(LogoSize.x * 0.5f + CastleSize.x * 0.35f));
            Castle(panel, "CastleRed", Castles + "Red.png", LogoSize.x * 0.5f + CastleSize.x * 0.35f);
        }

        private static void Castle(RectTransform panel, string name, string path, float x)
        {
            RectTransform rt = UiFactory.Centered(name, panel, new Vector2(0.5f, 1f), new Vector2(x, -96f), CastleSize);
            Image image = UiFactory.Image(rt, Color.white, false);
            image.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            image.preserveAspect = true;
        }

        // Два повзунки в ряд: «Музика» ліворуч, «Звуки» праворуч; підпис зліва від кожного.
        private static VolumeSettingsView BuildVolume(RectTransform panel, UiSkin skin, AudioMixer mixer)
        {
            Slider music = LabeledSlider(panel, skin, "MusicSlider", "Музика", -230f);
            Slider sfx = LabeledSlider(panel, skin, "SfxSlider", "Звуки", 230f);
            VolumeSettingsView view = panel.gameObject.AddComponent<VolumeSettingsView>();
            view.Setup(music, sfx, mixer);
            return view;
        }

        private static Slider LabeledSlider(RectTransform panel, UiSkin skin, string name, string label, float centerX)
        {
            // E8-T3: підпис над повзунком (а не ліворуч) — не виходить за край панелі.
            UiFactory.Head(UiFactory.Centered(name + "Label", panel, new Vector2(0.5f, 0.5f), new Vector2(centerX, SlidersY + 38f), new Vector2(SliderSize.x, 40f)),
                label, 28f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            RectTransform rt = UiFactory.Centered(name, panel, new Vector2(0.5f, 0.5f), new Vector2(centerX, SlidersY), SliderSize);
            Slider slider = UiFactory.Slider(rt, skin.BarFrame, GamePalette.Gold, skin.CostCircle, SliderHandle);   // E8-T9: фіолетовий — лише енергія
            rt.GetComponent<Image>().color = GamePalette.WoodDark;      // E8-T8: доріжка — темне дерево (сіра виглядала «наклеєною»)
            // Рецензія v1.2 (P2-7): бігунок — піксельний прямокутник з контуром чорнилом (кругла крапля була згладжена).
            Image handle = slider.handleRect.GetComponent<Image>();
            handle.sprite = null;
            handle.color = GamePalette.TextLight;
            slider.handleRect.sizeDelta = SliderHandleSize;
            Outline outline = handle.gameObject.AddComponent<Outline>();
            outline.effectColor = GamePalette.Ink;
            outline.effectDistance = new Vector2(3f, 3f);
            return slider;
        }
    }
}
