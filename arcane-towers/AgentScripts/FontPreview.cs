// ============================================================
// Клас: FontPreview
// Відповідальність: порівняльний кадр шрифтів для вибору заголовкового шрифту (E8-T3): у Play додає поверх гри Canvas з трьома колонками
//   (Comfortaa, Russo One, Pixelify Sans) на пергаменті та на стрічці — ті самі рядки гри; друкує відсутні гліфи кирилиці. Нічого не зберігає.
// Хто викликає / від чого залежить: агент у Play: `unity command script run --file AgentScripts/FontPreview.cs --entry ArcaneTowers.AgentScripts.FontPreview.Show`,
//   далі `capture game_view`; `.Hide` прибирає. Динамічні TMP_FontAsset з TTF у ThirdParty (лише в пам'яті). UiSkin-спрайти — з AssetDatabase.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.AgentScripts
{
    public static class FontPreview
    {
        private static readonly string[] Paths =
        {
            "Assets/ThirdParty/Comfortaa_OFL/Comfortaa-Variable.ttf",
            "Assets/ThirdParty/RussoOne_OFL/RussoOne-Regular.ttf",
            "Assets/ThirdParty/PixelifySans_OFL/PixelifySans-Variable.ttf"
        };
        private static readonly string[] Names = { "Comfortaa (зараз)", "Russo One", "Pixelify Sans" };
        private const string Panel = "Assets/ThirdParty/TinySwords_CC0/UI/Banners/Carved_9Slides.png";
        private const string Ribbon = "Assets/ThirdParty/TinySwords_CC0/UI/Ribbons/Ribbon_Blue_3Slides.png";

        /// <summary>Три колонки зразків поверх гри (Canvas Overlay, sortingOrder 1000).</summary>
        public static void Show()
        {
            var root = new GameObject("FontPreview");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            Box(root.transform, new Vector2(0f, 0f), new Vector2(1920f, 1080f), null, GamePalette.Dim(0.85f));
            for (int i = 0; i < Paths.Length; i++)
            {
                var font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Paths[i]));
                font.TryAddCharacters("АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя’«»–0123456789:", out string missing);
                Debug.Log("FontPreview " + Names[i] + ": відсутні гліфи «" + missing + "»");
                float x = -620f + i * 620f;
                Label(root.transform, font, Names[i], new Vector2(x, 450f), 34f, GamePalette.TextLight, 0f);
                Box(root.transform, new Vector2(x, 140f), new Vector2(580f, 520f), AssetDatabase.LoadAssetAtPath<Sprite>(Panel), Color.white);
                Label(root.transform, font, "ПЕРЕМОГА", new Vector2(x, 300f), 72f, GamePalette.TextDark, 0f);
                Label(root.transform, font, "Ви 2 : 1 ШІ", new Vector2(x, 210f), 44f, GamePalette.TextDark, 0f);
                Label(root.transform, font, "Легко · Нормально · Складно", new Vector2(x, 140f), 28f, GamePalette.TextDark, 0f);
                Label(root.transform, font, "Лікування  Вогняна куля", new Vector2(x, 80f), 28f, GamePalette.TextDark, 0f);
                Label(root.transform, font, "Башти: 1 – 0,  HP: 3670 – 685", new Vector2(x, 20f), 26f, GamePalette.TextDark, 0f);
                Box(root.transform, new Vector2(x, -230f), new Vector2(420f, 110f), AssetDatabase.LoadAssetAtPath<Sprite>(Ribbon), Color.white);
                Label(root.transform, font, "3:47", new Vector2(x, -222f), 60f, GamePalette.TextLight, 0.25f);
                Label(root.transform, font, "10   ×2 енергія   1500", new Vector2(x, -350f), 40f, GamePalette.TextLight, 0.25f);
            }
        }

        /// <summary>Прибирає кадр порівняння.</summary>
        public static void Hide()
        {
            Object.Destroy(GameObject.Find("FontPreview"));
        }

        private static void Box(Transform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            var go = new GameObject("Box", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
        }

        private static void Label(Transform parent, TMP_FontAsset font, string text, Vector2 pos, float size, Color color, float outline)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(580f, size * 1.4f);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            if (outline > 0f)
            {
                t.fontMaterial.EnableKeyword("OUTLINE_ON");
                t.outlineWidth = outline;
                t.outlineColor = GamePalette.Ink;
            }
        }
    }
}
