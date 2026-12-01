// ============================================================
// Клас: CardSlotBuilder
// Відповідальність: будує одну картку HUD (слот руки або «Далі») у стилі Tiny Swords (E8-T3): кнопка Button_Blue_9Slides з тонким бортиком,
//   назва Russo One всередині бортика (авто-розмір 14–24, до двох рядків), іконка по центру, ціна в «краплі» кольору енергії з обведеним числом,
//   затемнення «скільки бракує» (Filled Vertical від верху, колір GamePalette.Dim), золота рамка вибору. Позиція — центр картки у батьку.
//   E8-T7: рамка вибору — власна рамка із заокругленими кутами (ShapeSprites.CardFrame) золотом і ПІД краплею ціни; затемнення — в межах внутрішнього бортика;
//   «Далі» без назви (на 720p вона нечитабельна) — більша іконка. E8-T9: іконка — по центру вільного місця під назвою, на темнішому
//   колі-медальйоні (однаковий «слот» для всіх карт).
// Хто викликає / від чого залежить: HudBuilder (права панель). UiFactory, UiSkin, GamePalette → CardSlotView.Setup. Лише Editor.
// Ключові правила GDD: §5 — 4 карти в руці + наступна; §10 — HUD у стилі гри, текст не обрізаний.
// ============================================================
using ArcaneTowers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class CardSlotBuilder
    {
        private const float Border = 22f;          // внутрішній відступ від краю кнопки: бортик Tiny Swords 20 px при PixelArtPpu + 2 px повітря (E8-T5)
        private const float FrameOverhang = 6f;    // рамка вибору виступає за картку
        private const float DimInset = 14f;        // E8-T7: затемнення всередині бортика — не заходить на заокруглені кути (було 6)
        private const float NameHeight = 46f;      // до двох рядків назви
        private const float DimAlpha = 0.55f;
        private const float MedallionAlpha = 0.34f;  // E8-T9: коло під іконкою — темніше за тло картки (бірюзовий Дрон не зливається)
        private const float MedallionRatio = 0.92f;  // діаметр кола від розміру іконки

        /// <summary>Картка з центром у pos (якір anchor батька) і розміром size; interactive — слот руки (кнопка, рамка, назва), інакше «Далі» (без назви).</summary>
        public static CardSlotView Build(Transform parent, UiSkin skin, string name, int index, Vector2 anchor, Vector2 pos, Vector2 size, bool interactive)
        {
            RectTransform rt = UiFactory.Centered(name, parent, anchor, pos, size);
            Button button = null;
            if (interactive)
            {
                button = UiFactory.SpriteButton(rt, skin.ButtonNormal, skin.ButtonPressed);
            }
            else
            {
                UiFactory.Sliced(rt, skin.ButtonNormal, Color.white, false);
            }
            float scale = size.x / 180f;                                   // шрифти й іконка — пропорційно ширині (еталон 180 px)
            RectTransform nameRt = UiFactory.Rect("Name", rt, new Vector2(0.5f, 1f), new Vector2(0f, -Border + 4f), new Vector2(size.x - Border * 2f, NameHeight * scale));
            TMP_Text nameText = UiFactory.Head(nameRt, "", 24f * scale, skin, TextAlignmentOptions.Center, GamePalette.TextDark, false);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = 24f * scale;
            nameText.fontSizeMin = 14f * scale;
            nameText.textWrappingMode = TextWrappingModes.Normal;        // «Вогняна куля» — у два рядки, а не дрібно
            nameText.lineSpacing = -18f;
            nameRt.gameObject.SetActive(interactive);                     // E8-T7: «Далі» — лише іконка й ціна
            // E8-T9: вільне місце — від низу назви (або верхнього бортика в «Далі») до нижнього бортика; іконка по його центру.
            float freeTop = size.y * 0.5f - (interactive ? Border - 4f + NameHeight * scale : Border);
            float freeBottom = -size.y * 0.5f + Border;
            float iconSize = Mathf.Min(size.x - (interactive ? 64f : 36f) * scale, freeTop - freeBottom);
            float iconY = (freeTop + freeBottom) * 0.5f;
            float medallion = iconSize * MedallionRatio;
            Image disc = UiFactory.Image(UiFactory.Centered("Medallion", rt, new Vector2(0.5f, 0.5f), new Vector2(0f, iconY), new Vector2(medallion, medallion)),
                GamePalette.Dim(MedallionAlpha), false);
            disc.sprite = ShapeSprites.Disc();
            Image icon = UiFactory.Image(UiFactory.Centered("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0f, iconY), new Vector2(iconSize, iconSize)), Color.white, false);
            icon.preserveAspect = true;
            icon.enabled = false;
            Image dim = UiFactory.Image(UiFactory.Inset(UiFactory.Stretch("Dim", rt), DimInset, DimInset, DimInset, DimInset), GamePalette.Dim(DimAlpha), false);
            dim.sprite = skin.BarFrame;                                    // Filled потребує спрайта (з null fillAmount не діє)
            dim.type = Image.Type.Filled;
            dim.fillMethod = Image.FillMethod.Vertical;
            dim.fillOrigin = (int)Image.OriginVertical.Top;                // затемнений верх = частка, якої ще бракує
            dim.enabled = false;
            nameRt.SetAsLastSibling();                                     // E8-T9: назва над затемненням — читається й на недоступній картці
            Image frame = null;
            if (interactive)
            {
                // E8-T7: рамка із заокругленими кутами, як у картки (Kenney мала прямі, кнопка-спрайт давала оливкову смугу); ДО ціни — крапля поверх.
                RectTransform frameRt = UiFactory.Inset(UiFactory.Stretch("Frame", rt), -FrameOverhang, -FrameOverhang, -FrameOverhang, -FrameOverhang);
                frame = UiFactory.Sliced(frameRt, ShapeSprites.CardFrame(), GamePalette.Gold, false);
                frame.fillCenter = false;   // лише бортик — середина картки видима
                frame.enabled = false;
            }
            float circle = (interactive ? 58f : 64f) * scale;            // на малій «Далі» крапля відносно більша — число читається
            RectTransform costRt = UiFactory.Centered("Cost", rt, new Vector2(1f, 0f), new Vector2(-circle * 0.25f, circle * 0.25f), new Vector2(circle, circle));
            Image costDrop = UiFactory.Image(costRt, GamePalette.Energy, false);
            costDrop.sprite = skin.CostCircle;
            TMP_Text costText = UiFactory.Head(UiFactory.Stretch("Label", costRt), "", 32f * scale, skin, TextAlignmentOptions.CenterGeoAligned, GamePalette.TextLight, true);   // E8-T9: цифра по центру краплі
            CardSlotView view = rt.gameObject.AddComponent<CardSlotView>();
            view.Setup(index, button, dim, frame, nameText, costText, icon, costDrop);
            return view;
        }
    }
}
