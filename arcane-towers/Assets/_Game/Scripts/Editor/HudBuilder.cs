// ============================================================
// Клас: HudBuilder
// Відповідальність: генерує Canvas «HUD» (Overlay, CanvasScaler 1920×1080, match 0,5) для 16:9 (E8-T3): HUD бою — дві пергаментні панелі
//   по боках від арени, що ніколи її не перекривають: ліва вгорі — таймер на жовтій стрічці, рахунок знищених башт «Ви / ШІ» на синій і червоній
//   стрічках, рівень ШІ; права внизу — «Далі» з наступною картою, рука 2×2, смуга енергії з числом у «краплі». Плюс екран результату й меню.
//   Усе — під вузлом BattleHud (ховається, поки відкрите меню). Кольори — GamePalette, шрифти — UiSkin.
//   E8-T7: стрічка таймера в останню хвилину червоніє (TimerView.SetupRibbon), банер «Остання хвилина» — жовтий («увага», не колір гравця),
//   «Далі» й міні-картка — по центру панелі, дрібні підписи лівої панелі +2 pt.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena. CardSlotBuilder, EndScreenBuilder, StartPanelBuilder, UiFactory → UIManager.Setup. Лише Editor.
// Ключові правила GDD: розділ UI — «HUD ліворуч/праворуч/знизу на 16:9»; §5 — 4 карти + наступна; §4 — енергія 0..10.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class HudBuilder
    {
        private const int EnergySegments = 10;                       // поділки = MatchRules.energyMax (лише візуал)
        private const float Margin = 24f;
        private const float BarPadding = 7f;                         // заповнення всередині рамки смуги
        private static readonly Vector2 Reference = new Vector2(1920f, 1080f);
        // Арена на 1920×1080 займає x ≈ 704…1216 px, протока — до ≈ 590 і 1330: панелі ширші за 420 px заходили б на воду біля острова.
        private static readonly Vector2 LeftPanelSize = new Vector2(400f, 476f);   // рецензія v1.2: +76 — ряд кнопок «Пауза» / «Меню»
        private static readonly Vector2 PauseButtonSize = new Vector2(168f, 62f);
        private const float PauseTextY = 290f;                       // рецензія 3: напис «Пауза» над мостами, а не на них
        private static readonly Vector2 RightPanelSize = new Vector2(420f, 770f);
        private static readonly Vector2 SlotSize = new Vector2(176f, 232f);
        private static readonly Vector2 NextSize = new Vector2(112f, 148f);
        private const float SlotGap = 16f;
        private static readonly Vector2 EnergySize = new Vector2(320f, 52f);
        private const float EnergyY = 58f;                           // центр смуги від низу правої панелі

        /// <summary>Створює Canvas HUD і повертає UIManager із проставленими view.</summary>
        public static UIManager Build(StructureHpBar[] hpBars, string[] levelNames, AudioMixer mixer, string[] taglines = null)
        {
            UiSkin skin = UiSkin.Load();
            Vfx.FeelSettings feel = FeelBuilder.CreateOrLoad();
            var canvasGo = new GameObject("HUD", typeof(RectTransform));
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform battle = UiFactory.Stretch("BattleHud", canvasGo.transform);
            GameObject pauseOverlay = BuildPauseOverlay(battle, skin);
            ScoreView score = BuildLeftPanel(battle, skin, feel, out TimerView timer);
            RectTransform right = Panel("RightPanel", battle, skin, new Vector2(1f, 0f), new Vector2(-Margin, Margin), RightPanelSize);
            EnergyBarView energy = BuildEnergyBar(right, skin);
            var slots = new CardSlotView[Deck.HandSize];
            for (int i = 0; i < slots.Length; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (SlotSize.x + SlotGap) * 0.5f;              // 0 1 — верхній ряд, 2 3 — нижній
                float y = EnergyY + EnergySize.y * 0.5f + 20f + SlotSize.y * 0.5f + (i < 2 ? SlotSize.y + SlotGap : 0f);
                slots[i] = CardSlotBuilder.Build(right, skin, "CardSlot_" + i, i, new Vector2(0.5f, 0f), new Vector2(x, y), SlotSize, true);
            }
            float nextY = RightPanelSize.y - 26f - NextSize.y * 0.5f;
            // E8-T7: напис і міні-картка — група по центру панелі (раніше напис висів ліворуч із порожнечею).
            UiFactory.Head(UiFactory.Centered("NextLabel", right, new Vector2(0.5f, 0f), new Vector2(-62f, nextY), new Vector2(130f, 44f)),
                "Далі", 32f, skin, TextAlignmentOptions.Right, GamePalette.TextDark, false);
            CardSlotView next = CardSlotBuilder.Build(right, skin, "NextCard", -1, new Vector2(0.5f, 0f), new Vector2(68f, nextY), NextSize, false);
            // E8-T5: банери над ареною (у межах BattleHud — сховані разом із ним у меню).
            // E8-T7: «Бій!» — вужча стрічка (3 літери); «Остання хвилина» — жовта (увага; синя = колір гравця), вища, текст ≥ 36 px.
            BannerView fight = MomentsBuilder.Banner(battle, skin, "FightBanner", skin.RibbonRed, new Vector2(0f, 120f), new Vector2(420f, 130f), 80f, feel);
            PauseView pause = BuildPauseButtons(score.GetComponent<RectTransform>(), skin, pauseOverlay);   // після правої панелі: порядок вузлів — у методі
            BannerView last = MomentsBuilder.Banner(battle, skin, "FinalMinuteBanner", skin.Ribbon, new Vector2(0f, 200f), new Vector2(840f, 116f), 42f, feel);   // E8-T9: вужчий і вище — менше закриває бій
            EndScreenView end = EndScreenBuilder.Build(canvasGo.transform, skin, feel);
            StartPanelView start = StartPanelBuilder.Build(canvasGo.transform, skin, levelNames, taglines, mixer, feel, out VolumeSettingsView volume);
            start.SetupCards(start.CardsButton, CardsPanelBuilder.Build(canvasGo.transform, skin));   // сторінка «Карти» — поверх меню
            ScreenFader fader = MomentsBuilder.Fader(canvasGo.transform, feel);   // останній — поверх меню й результату
            UIManager ui = canvasGo.AddComponent<UIManager>();
            ui.Setup(timer, energy, slots, next, end, start, hpBars, volume);
            BattleHudView battleView = battle.gameObject.AddComponent<BattleHudView>();
            battleView.Setup(score);
            battleView.SetupBanners(fight, last);
            battleView.SetupPause(pause);
            if (hpBars.Length > 0) battleView.SetupWorldBars(hpBars[0].transform.parent.gameObject);   // E8-T8: HpBars ховаються в меню
            ui.SetupBattleHud(battleView, fader);
            return ui;
        }

        // Пергаментна панель Tiny Swords із якорем і pivot у куті екрана.
        private static RectTransform Panel(string name, Transform parent, UiSkin skin, Vector2 corner, Vector2 pos, Vector2 size)
        {
            RectTransform rt = UiFactory.Rect(name, parent, corner, pos, size);
            UiFactory.Sliced(rt, skin.Panel, Color.white, false);
            return rt;
        }

        // Ліва панель: таймер на жовтій стрічці, «Знищено башт» і дві стрічки рахунку, рівень ШІ.
        private static ScoreView BuildLeftPanel(Transform parent, UiSkin skin, Vfx.FeelSettings feel, out TimerView timer)
        {
            RectTransform panel = Panel("LeftPanel", parent, skin, new Vector2(0f, 1f), new Vector2(Margin, -Margin), LeftPanelSize);
            RectTransform timerRt = UiFactory.Centered("TimerText", panel, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(330f, 92f));
            Image ribbon = UiFactory.Sliced(timerRt, skin.Ribbon, Color.white, false);
            TMP_Text time = UiFactory.RibbonText(timerRt, skin.Ribbon, 60f, "4:00", 52f, skin, GamePalette.TextDark, true);   // E8-T7: з обведенням — світлий текст на червоній стрічці; E8-T9: по центру смуги
            time.textWrappingMode = TextWrappingModes.NoWrap;   // «0:59  ×2» — один рядок
            timer = timerRt.gameObject.AddComponent<TimerView>();
            timer.Setup(time);
            timer.SetupRibbon(ribbon, skin.Ribbon, skin.RibbonRed, feel);
            UiFactory.Head(UiFactory.Centered("ScoreLabel", panel, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(340f, 36f)),
                "Знищено споруд", 28f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            // Стрічки одна під одною: 3-slice хвости по 64 px — текст має влазити між ними (VisualAudit, категорія 6).
            TMP_Text player = Ribbon(panel, skin, skin.RibbonBlue, "ScorePlayer", -205f, "Ви  0");
            TMP_Text enemy = Ribbon(panel, skin, skin.RibbonRed, "ScoreEnemy", -277f, "ШІ  0");
            TMP_Text level = UiFactory.Head(UiFactory.Centered("Level", panel, new Vector2(0.5f, 1f), new Vector2(0f, -352f), new Vector2(360f, 40f)),
                "", 28f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            ScoreView score = panel.gameObject.AddComponent<ScoreView>();
            score.Setup(player, enemy, level);
            return score;
        }

        // Рецензія v1.2 (P1-3): затемнення поля з написом «Пауза»; ловить кліки, щоб на паузі не можна було зіграти карту.
        private static GameObject BuildPauseOverlay(Transform battle, UiSkin skin)
        {
            RectTransform rt = UiFactory.Stretch("PauseOverlay", battle);
            UiFactory.Image(rt, GamePalette.Dim(0.6f), true);
            TMP_Text text = UiFactory.Head(UiFactory.Centered("Label", rt, new Vector2(0.5f, 0.5f), new Vector2(0f, PauseTextY), new Vector2(600f, 120f)),
                "Пауза", 90f, skin, TextAlignmentOptions.Center, GamePalette.TextLight, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return rt.gameObject;
        }

        // Рецензія v1.2 (P1-3): унизу лівої панелі — «Пауза» і «Меню» (вихід із матчу без очікування кінця).
        private static PauseView BuildPauseButtons(RectTransform panel, UiSkin skin, GameObject overlay)
        {
            float x = (PauseButtonSize.x + 12f) * 0.5f;
            Button pauseButton = SmallButton(panel, skin, "PauseButton", -x, "Пауза", out TMP_Text pauseText);
            Button menuButton = SmallButton(panel, skin, "MenuButton", x, "Меню", out TMP_Text menuText);
            PauseView view = panel.gameObject.AddComponent<PauseView>();
            view.Setup(pauseButton, menuButton, pauseText, menuText, overlay);
            view.SetupConfirm(skin.ButtonNormal, skin.ButtonAccent);   // рецензія 3: «Вийти?» — червона кнопка, не лише інший текст
            overlay.transform.SetAsLastSibling();                      // рецензія 3: затемнення паузи накриває й картки правої панелі…
            panel.SetAsLastSibling();                                  // …а ліва панель із кнопками лишається зверху
            return view;
        }

        private static Button SmallButton(RectTransform panel, UiSkin skin, string name, float x, string label, out TMP_Text text)
        {
            RectTransform rt = UiFactory.Centered(name, panel, new Vector2(0.5f, 0f), new Vector2(x, 28f + PauseButtonSize.y * 0.5f), PauseButtonSize);
            Button button = UiFactory.SpriteButton(rt, skin.ButtonNormal, skin.ButtonPressed);
            text = UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", rt), 10f, 8f, 10f, 4f), label, 28f, skin, TextAlignmentOptions.CenterGeoAligned,
                GamePalette.TextLight, true);
            return button;
        }

        private static TMP_Text Ribbon(RectTransform panel, UiSkin skin, Sprite sprite, string name, float y, string text)
        {
            RectTransform rt = UiFactory.Centered(name, panel, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(300f, 64f));
            UiFactory.Sliced(rt, sprite, Color.white, false);
            return UiFactory.RibbonText(rt, sprite, 64f, text, 32f, skin, GamePalette.TextLight, true);
        }

        // Унизу правої панелі: рамка (сіра Kenney, тонована чорнилом), фіолетове заповнення з поділками; ліворуч — «крапля» з числом.
        private static EnergyBarView BuildEnergyBar(RectTransform panel, UiSkin skin)
        {
            RectTransform rt = UiFactory.Centered("EnergyBar", panel, new Vector2(0.5f, 0f), new Vector2(34f, EnergyY), EnergySize);
            UiFactory.Sliced(rt, skin.BarFrame, GamePalette.Dim(0.9f), false);
            RectTransform fillRt = UiFactory.Inset(UiFactory.Stretch("Fill", rt), BarPadding, BarPadding, BarPadding, BarPadding);
            Image fill = UiFactory.Image(fillRt, GamePalette.Energy, false);
            fill.sprite = skin.BarFrame;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            for (int i = 1; i < EnergySegments; i++)
            {
                RectTransform tick = UiFactory.Rect("Tick_" + i, rt, new Vector2(0f, 0.5f), new Vector2(i * EnergySize.x / EnergySegments, 0f),
                    new Vector2(3f, EnergySize.y - BarPadding * 2f));
                UiFactory.Image(tick, GamePalette.Dim(0.5f), false);
            }
            RectTransform dropRt = UiFactory.Centered("EnergyDrop", panel, new Vector2(0.5f, 0f), new Vector2(-150f, EnergyY), new Vector2(84f, 84f));
            UiFactory.Image(dropRt, GamePalette.Energy, false).sprite = skin.CostCircle;
            TMP_Text number = UiFactory.Head(UiFactory.Stretch("EnergyText", dropRt), "5", 46f, skin, TextAlignmentOptions.CenterGeoAligned, GamePalette.TextLight, true);
            EnergyBarView view = rt.gameObject.AddComponent<EnergyBarView>();
            view.Setup(fill, number);
            return view;
        }
    }
}
