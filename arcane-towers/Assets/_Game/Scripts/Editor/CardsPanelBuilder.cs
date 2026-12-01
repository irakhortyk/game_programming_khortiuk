// ============================================================
// Клас: CardsPanelBuilder
// Відповідальність: будує сторінку «Карти» (CardsPanelView) у Canvas HUD: затемнення на весь екран, пергаментна панель із заголовком, сітка
//   комірок (Columns у ряд) — по одній на кожну CardData з Data/Cards (війська за ціною, потім заклинання) — і кнопка «Назад». У комірці:
//   медальйон з іконкою, назва, «крапля» з ціною, текст характеристик (заповнює CardsPanelView.Show).
// Хто викликає / від чого залежить: HudBuilder.Build (після StartPanel — сторінка поверх меню). UiFactory, UiSkin, ShapeSprites, CardData. Лише Editor.
// Ключові правила GDD: §5–§6; нова карта потрапляє на сторінку після Build Arena без правки коду.
// ============================================================
using System.Linq;
using ArcaneTowers.Cards;
using ArcaneTowers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class CardsPanelBuilder
    {
        private const string CardsRoot = "Assets/_Game/Data/Cards";
        private const int Columns = 4;
        private static readonly Vector2 CellSize = new Vector2(380f, 310f);
        private const float Gap = 18f;
        private const float IconSize = 100f, CostSize = 54f;
        private const float TitleHeight = 120f, FooterHeight = 120f, Padding = 44f;
        private static readonly Vector2 CloseSize = new Vector2(280f, 84f);

        /// <summary>Сторінка з усіма картами; схована до CardsPanelView.Show.</summary>
        public static CardsPanelView Build(Transform root, UiSkin skin)
        {
            CardData[] cards = LoadCards();
            int rows = Mathf.CeilToInt(cards.Length / (float)Columns);
            var gridSize = new Vector2(Columns * CellSize.x + (Columns - 1) * Gap, rows * CellSize.y + (rows - 1) * Gap);
            RectTransform rt = UiFactory.Stretch("CardsPanel", root);
            UiFactory.Image(rt, GamePalette.Dim(0.85f), true);             // перекриває меню й кліки по ньому
            RectTransform panel = UiFactory.Rect("Panel", rt, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(gridSize.x + Padding * 2f, gridSize.y + TitleHeight + FooterHeight));
            UiFactory.Sliced(panel, skin.Panel, Color.white, false);
            UiFactory.Head(UiFactory.Centered("Title", panel, new Vector2(0.5f, 1f), new Vector2(0f, -TitleHeight * 0.5f - 6f), new Vector2(600f, 70f)),
                "Карти", 56f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            var icons = new Image[cards.Length];
            var names = new TMP_Text[cards.Length];
            var costs = new TMP_Text[cards.Length];
            var stats = new TMP_Text[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                int inRow = Mathf.Min(Columns, cards.Length - i / Columns * Columns);   // останній ряд може бути неповний — центруємо
                float rowWidth = inRow * CellSize.x + (inRow - 1) * Gap;
                float x = -rowWidth * 0.5f + CellSize.x * 0.5f + i % Columns * (CellSize.x + Gap);
                float y = -TitleHeight - CellSize.y * 0.5f - i / Columns * (CellSize.y + Gap);
                RectTransform cell = UiFactory.Centered("Card_" + cards[i].cardId, panel, new Vector2(0.5f, 1f), new Vector2(x, y), CellSize);
                BuildCell(cell, skin, out icons[i], out names[i], out costs[i], out stats[i]);
            }
            RectTransform closeRt = UiFactory.Centered("CloseButton", panel, new Vector2(0.5f, 0f), new Vector2(0f, FooterHeight * 0.5f + 6f), CloseSize);
            Button close = UiFactory.SpriteButton(closeRt, skin.ButtonNormal, skin.ButtonPressed);
            UiFactory.Head(UiFactory.Inset(UiFactory.Stretch("Label", closeRt), 16f, 12f, 16f, 6f), "Назад", 40f, skin, TextAlignmentOptions.CenterGeoAligned,
                GamePalette.TextLight, true);
            CardsPanelView view = rt.gameObject.AddComponent<CardsPanelView>();
            view.Setup(rt.gameObject, close, cards, icons, names, costs, stats);
            return view;
        }

        // Комірка: ліворуч медальйон з іконкою й «крапля» ціни, праворуч назва й характеристики.
        private static void BuildCell(RectTransform cell, UiSkin skin, out Image icon, out TMP_Text name, out TMP_Text cost, out TMP_Text stats)
        {
            UiFactory.Sliced(cell, skin.ButtonNormal, Color.white, false);
            name = UiFactory.Head(UiFactory.Centered("Name", cell, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(CellSize.x - 40f, 44f)),
                "", 30f, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            var iconPos = new Vector2(28f + IconSize * 0.5f, -70f - IconSize * 0.5f);
            Image disc = UiFactory.Image(UiFactory.Centered("Medallion", cell, new Vector2(0f, 1f), iconPos, new Vector2(IconSize, IconSize)), GamePalette.Dim(0.34f), false);
            disc.sprite = ShapeSprites.Disc();
            icon = UiFactory.Image(UiFactory.Centered("Icon", cell, new Vector2(0f, 1f), iconPos, new Vector2(IconSize, IconSize)), Color.white, false);
            icon.preserveAspect = true;
            RectTransform costRt = UiFactory.Centered("Cost", cell, new Vector2(0f, 1f), iconPos + new Vector2(0f, -IconSize * 0.5f - CostSize * 0.5f - 10f),
                new Vector2(CostSize, CostSize));
            UiFactory.Image(costRt, GamePalette.Energy, false).sprite = skin.CostCircle;
            cost = UiFactory.Head(UiFactory.Stretch("Label", costRt), "", 30f, skin, TextAlignmentOptions.CenterGeoAligned, GamePalette.TextLight, true);
            float statsX = 28f + IconSize + 18f;
            RectTransform statsRt = UiFactory.Rect("Stats", cell, new Vector2(0f, 1f), new Vector2(statsX, -72f), new Vector2(CellSize.x - statsX - 22f, CellSize.y - 100f));
            stats = UiFactory.Head(statsRt, "", 21f, skin, TextAlignmentOptions.TopLeft, GamePalette.TextDark, false);
            stats.textWrappingMode = TextWrappingModes.Normal;
            stats.enableAutoSizing = true;                                  // довгий рядок «Б'є: …» не має вилазити з комірки
            stats.fontSizeMax = 21f;
            stats.fontSizeMin = 15f;
        }

        // Усі карти гри: війська, потім заклинання; усередині — за ціною, далі за назвою (сталий порядок).
        private static CardData[] LoadCards()
        {
            return AssetDatabase.FindAssets("t:CardData", new[] { CardsRoot })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(c => c.kind).ThenBy(c => c.cost).ThenBy(c => c.displayName).ToArray();
        }
    }
}
