// ============================================================
// Клас: UiFactory
// Відповідальність: короткі хелпери для побудови uGUI кодом: RectTransform з якорем, розтягнутий на батька, Image, TMP-текст, Button. Лише Editor.
// Хто викликає / від чого залежить: HudBuilder. Залежить від uGUI і TextMeshPro.
// Ключові правила GDD: §Р2 — uGUI + TextMeshPro.
// ============================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    public static class UiFactory
    {
        /// <summary>Елемент із точковим якорем (anchorMin = anchorMax = pivot = anchor), зсувом pos і розміром size.</summary>
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Елемент із точковим якорем anchor, але pivot по центру: pos — центр елемента відносно якоря (картки, стрічки в панелях, E8-T3).</summary>
        public static RectTransform Centered(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform rt = Rect(name, parent, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            return rt;
        }

        /// <summary>Текст заголовковим шрифтом (Russo One, E8-T3); outlined — світлий текст з обведенням чорнилом (кнопки, стрічки, числа).</summary>
        public static TMP_Text Head(RectTransform rt, string text, float fontSize, UiSkin skin, TextAlignmentOptions alignment, Color color, bool outlined)
        {
            TMP_Text t = Text(rt, text, fontSize, skin.HeadFont, alignment, color);
            if (outlined)
            {
                t.fontSharedMaterial = skin.HeadOutline;
            }
            return t;
        }

        /// <summary>Відступ усіх країв від батька (px UI) — текст не заходить на 9-slice бортик кнопки чи картки.</summary>
        public static RectTransform Inset(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>E8-T9: текст на стрічці — по центру видимої смуги (рядки з непрозорими пікселями в середньому стовпці спрайта, без «хвостів»
        /// знизу), side — відступ від кінців стрічки; вирівнювання за геометрією гліфів (CenterGeoAligned), а не за рядком шрифту.</summary>
        public static TMP_Text RibbonText(RectTransform ribbon, Sprite sprite, float side, string text, float fontSize, UiSkin skin, Color color, bool outlined)
        {
            Vector2 band = OpaqueRows(sprite);
            float h = ribbon.rect.height;
            RectTransform label = Inset(Stretch("Label", ribbon), side, h * band.x, side, h * (1f - band.y));
            return Head(label, text, fontSize, skin, TextAlignmentOptions.CenterGeoAligned, color, outlined);
        }

        private static readonly System.Collections.Generic.Dictionary<Sprite, Vector2> BandCache = new System.Collections.Generic.Dictionary<Sprite, Vector2>();

        // Частки висоти спрайта (низ, верх), де в середньому стовпці альфа > 0,5. PNG читається з диска (текстура паку не Read/Write).
        private static Vector2 OpaqueRows(Sprite sprite)
        {
            if (BandCache.TryGetValue(sprite, out Vector2 cached)) return cached;
            var tex = new Texture2D(2, 2);
            tex.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite)));
            Rect r = sprite.rect;
            int x = (int)r.center.x, lo = -1, hi = -1;
            for (int y = (int)r.yMin; y < (int)r.yMax; y++)
            {
                if (tex.GetPixel(x, y).a <= 0.5f) continue;
                if (lo < 0) lo = y;
                hi = y;
            }
            Object.DestroyImmediate(tex);
            Vector2 band = lo < 0 ? new Vector2(0f, 1f) : new Vector2((lo - r.yMin) / r.height, (hi + 1 - r.yMin) / r.height);
            BandCache[sprite] = band;
            return band;
        }

        /// <summary>Елемент, розтягнутий на весь батьківський прямокутник.</summary>
        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(RectTransform rt, Color color, bool raycastTarget)
        {
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static TMP_Text Text(RectTransform rt, string text, float fontSize, TMP_FontAsset font, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.font = font;
            t.alignment = alignment;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Кнопка з фоном-Image (targetGraphic) без напису; напис додається окремо через Text.</summary>
        public static Button Button(RectTransform rt, Color color)
        {
            Image background = Image(rt, color, true);
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            return button;
        }

        /// <summary>Image зі спрайтом у режимі Sliced (9-slice; межі — з імпорту спрайта), E4-T8.</summary>
        public static Image Sliced(RectTransform rt, Sprite sprite, Color color, bool raycastTarget)
        {
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;   // повна назва: у класі є метод Image(...)
            if (sprite != null && sprite.texture.filterMode == FilterMode.Point)
            {
                image.pixelsPerUnitMultiplier = UiSkin.PixelArtPpu;   // E8-T3: піксель Tiny Swords = 1 UI-одиниця — тонкий чіткий бортик
            }
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>Горизонтальний uGUI Slider 0…1: рамка (sliced), заповнення кольором, кругла ручка. Значення — у VolumeSettingsView.</summary>
        public static Slider Slider(RectTransform rt, Sprite frame, Color fillColor, Sprite handleSprite, float handleSize)
        {
            Sliced(rt, frame, Color.white, true);
            RectTransform fillArea = Stretch("Fill Area", rt);
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-6f, -6f);
            RectTransform fill = Stretch("Fill", fillArea);
            Image(fill, fillColor, false);
            RectTransform handleArea = Stretch("Handle Slide Area", rt);
            handleArea.offsetMin = new Vector2(handleSize * 0.5f, 0f);
            handleArea.offsetMax = new Vector2(-handleSize * 0.5f, 0f);
            RectTransform handle = Rect("Handle", handleArea, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(handleSize, handleSize));
            Image handleImage = Image(handle, Color.white, true);
            handleImage.sprite = handleSprite;
            Slider slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        /// <summary>Кнопка зі спрайтом Tiny Swords: звичайний/натиснутий через SpriteSwap; напис додається окремо через Text.</summary>
        public static Button SpriteButton(RectTransform rt, Sprite normal, Sprite pressed)
        {
            Image background = Sliced(rt, normal, Color.white, true);
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.highlightedSprite = normal;
            state.pressedSprite = pressed;
            state.selectedSprite = normal;
            button.spriteState = state;
            return button;
        }
    }
}
