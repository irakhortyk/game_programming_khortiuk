// ============================================================
// Клас: UiSkin
// Відповідальність: набір спрайтів і шрифтів HUD/меню в одному місці: панелі й кнопки Tiny Swords (Carved_9Slides, Button_Blue/Red_9Slides,
//   стрічки Ribbon_Yellow/Blue/Red_3Slides), рамка вибору й елементи смуг Kenney UI Pack (сірі — тонуються кольорами GamePalette), шрифти:
//   Font (Comfortaa — дрібний текст) і HeadFont (Russo One — заголовки, числа, кнопки) з пресетом обведення HeadOutline. Кольори — лише
//   GamePalette (E8-T3). Лише дані для білдерів; жодної логіки.
// Хто викликає / від чого залежить: HudBuilder, HudPanelsBuilder, CardSlotBuilder, EndScreenBuilder, StartPanelBuilder через UiSkin.Load(). 9-slice межі
//   спрайтів — SpriteImportRules.NineSliceBorders. Лише Editor.
// Ключові правила GDD: §10 — HUD у стилі гри; §Р2 — uGUI + TMP.
// ============================================================
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public class UiSkin
    {
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/UI/";
        private const string Kenney = "Assets/ThirdParty/Kenney_UIPack/PNG/";

        /// <summary>Множник PPU для 9-slice Tiny Swords (PPU спрайта 64, reference PPU Canvas 100): 1 піксель арту = 1 UI-одиниця — тонкі чіткі бортики.</summary>
        public const float PixelArtPpu = 100f / 64f;

        public TMP_FontAsset Font;           // Comfortaa — дрібний описовий текст
        public TMP_FontAsset HeadFont;       // Russo One — заголовки, числа, кнопки, назви карт (E8-T3)
        public Material HeadOutline;         // HeadFont з обведенням чорнилом — світлий текст на кольоровому
        public Sprite Panel;                 // Carved_9Slides — пергаментна панель
        public Sprite ButtonNormal;          // Button_Blue_9Slides
        public Sprite ButtonPressed;         // Button_Blue_9Slides_Pressed
        public Sprite ButtonAccent;          // Button_Red_9Slides — «Грати»
        public Sprite ButtonAccentPressed;   // Button_Red_9Slides_Pressed
        public Sprite Ribbon;                // Ribbon_Yellow_3Slides — таймер
        public Sprite RibbonBlue;            // Ribbon_Blue_3Slides — рахунок гравця
        public Sprite RibbonRed;             // Ribbon_Red_3Slides — рахунок ШІ
        public Sprite Frame;                 // Kenney Yellow button_square_border — рамка вибору (прозора середина), тонується Gold
        public Sprite BarFrame;              // Kenney Grey button_rectangle_flat — рамка і заповнення смуг, тонується
        public Sprite CostCircle;            // «крапля» ціни, тонується Energy; E8-T9 — піксельна ShapeSprites.PixelDrop (було розмите коло Kenney)

        /// <summary>Завантажує всі спрайти й шрифти; виняток, якщо чогось немає (E4-T1 паки, E4-T2 імпорт).</summary>
        public static UiSkin Load()
        {
            return new UiSkin
            {
                Font = TmpSetup.GetOrCreateGameFont(),
                HeadFont = TmpSetup.GetOrCreateHeadFont(),
                HeadOutline = TmpSetup.GetOrCreateHeadOutline(),
                Panel = Sprite(Ts + "Banners/Carved_9Slides.png"),
                ButtonNormal = Sprite(Ts + "Buttons/Button_Blue_9Slides.png"),
                ButtonPressed = Sprite(Ts + "Buttons/Button_Blue_9Slides_Pressed.png"),
                ButtonAccent = Sprite(Ts + "Buttons/Button_Red_9Slides.png"),
                ButtonAccentPressed = Sprite(Ts + "Buttons/Button_Red_9Slides_Pressed.png"),
                Ribbon = Sprite(Ts + "Ribbons/Ribbon_Yellow_3Slides.png"),
                RibbonBlue = Sprite(Ts + "Ribbons/Ribbon_Blue_3Slides.png"),
                RibbonRed = Sprite(Ts + "Ribbons/Ribbon_Red_3Slides.png"),
                Frame = Sprite(Kenney + "Yellow/Default/button_square_border.png"),
                BarFrame = Sprite(Kenney + "Grey/Default/button_rectangle_flat.png"),
                CostCircle = ShapeSprites.PixelDrop(),
            };
        }

        private static Sprite Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new System.InvalidOperationException("UiSkin: немає спрайта " + path);
            return sprite;
        }
    }
}
