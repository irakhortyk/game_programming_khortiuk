// ============================================================
// Клас: TmpSetup
// Відповідальність: готує TextMeshPro: тихий імпорт TMP Essentials; статичний шрифт гри Art/Fonts/GameFont SDF.asset з Comfortaa (OFL, кирилиця) —
//   усі потрібні символи додаються одразу (ASCII, кирилиця, Ґґ, типографіка), атлас далі не росте, тож асет не брудниться у грі; fallback —
//   LiberationSans SDF для рідкісних символів; TMP Settings отримує GameFont як шрифт за замовчуванням. E8-T3: заголовковий HeadFont SDF з Russo One
//   (OFL) — заголовки, числа, кнопки, назви карт — і пресет HeadFont SDF Outline (обведення чорнилом GamePalette.Ink) для світлого тексту на кольоровому. Лише Editor.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena (EnsureEssentials, SetDefaultFont, шрифт для HP-смуг), UiSkin.Load. Пакет com.unity.ugui (TMP).
// Ключові правила GDD: §Р2 — uGUI + TextMeshPro; HUD українською (кирилиця обов'язкова).
// ============================================================
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ArcaneTowers.Editor
{
    public static class TmpSetup
    {
        private const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string FallbackSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string GameSourcePath = "Assets/ThirdParty/Comfortaa_OFL/Comfortaa-Variable.ttf";
        private const string ArtFolder = "Assets/_Game/Art";
        private const string FontFolder = ArtFolder + "/Fonts";
        public const string GameFontPath = FontFolder + "/GameFont SDF.asset";
        private const string HeadSourcePath = "Assets/ThirdParty/RussoOne_OFL/RussoOne-Regular.ttf";
        public const string HeadFontPath = FontFolder + "/HeadFont SDF.asset";
        public const string HeadOutlinePath = FontFolder + "/HeadFont SDF Outline.mat";
        private const float OutlineWidth = 0.22f;      // частка SDF: ≈ 2 px обведення на 40-px тексті
        private const string EssentialsPackage = "/Package Resources/TMP Essential Resources.unitypackage";
        private const int SamplingPointSize = 72;
        private const int AtlasPadding = 8;
        private const int AtlasSize = 2048;

        /// <summary>true, якщо TMP Essentials уже в проєкті; інакше запускає тихий імпорт і повертає false (повторити Build Arena після імпорту).</summary>
        public static bool EnsureEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(SettingsPath) != null)
            {
                return true;
            }
            UnityEditor.PackageManager.PackageInfo ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
#pragma warning disable 0618   // E6-T4: ImportPackage позначено застарілим, але TMP Essentials — саме .unitypackage у пакеті ugui; іншого шляху тихого імпорту нема
            AssetDatabase.ImportPackage(ugui.resolvedPath + EssentialsPackage, false);
#pragma warning restore 0618
            Debug.LogWarning("TmpSetup: імпортую TMP Essential Resources — запусти Build Arena ще раз після імпорту.");
            return false;
        }

        /// <summary>Статичний TMP-шрифт гри (Comfortaa, SDF 72 pt, атлас 2048) із повним набором символів. Створюється один раз у Art/Fonts.</summary>
        public static TMP_FontAsset GetOrCreateGameFont()
        {
            return GetOrCreate(GameSourcePath, GameFontPath, "GameFont");
        }

        /// <summary>Заголовковий шрифт (E8-T3): Russo One, той самий набір символів і параметри атласу, що й GameFont.</summary>
        public static TMP_FontAsset GetOrCreateHeadFont()
        {
            return GetOrCreate(HeadSourcePath, HeadFontPath, "HeadFont");
        }

        /// <summary>Пресет матеріалу HeadFont з обведенням чорнилом (світлий текст на кнопках, стрічках, смугах). Створюється один раз.</summary>
        public static Material GetOrCreateHeadOutline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(HeadOutlinePath);
            if (existing != null)
            {
                return existing;
            }
            TMP_FontAsset font = GetOrCreateHeadFont();
            var mat = new Material(font.material) { name = "HeadFont SDF Outline" };
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, ArcaneTowers.UI.GamePalette.Ink);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, OutlineWidth * 0.5f);   // обведення «з'їдає» гліф — трохи потовщуємо
            AssetDatabase.CreateAsset(mat, HeadOutlinePath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static TMP_FontAsset GetOrCreate(string sourcePath, string assetPath, string name)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new System.InvalidOperationException("TmpSetup: немає шрифту " + sourcePath);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize,
                AtlasPopulationMode.Dynamic, false);
            font.TryAddCharacters(CharacterSet(), out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("TmpSetup: у " + name + " немає символів: " + missing + " — їх дасть fallback LiberationSans");
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;       // далі атлас не змінюється
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackSdfPath);
            if (fallback != null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            }
            if (!AssetDatabase.IsValidFolder(FontFolder))
            {
                AssetDatabase.CreateFolder(ArtFolder, "Fonts");
            }
            AssetDatabase.CreateAsset(font, assetPath);
            font.material.name = name + " SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);          // матеріал і атлас — під-асети, як у меню Create → TextMeshPro → Font Asset
            font.atlasTexture.name = name + " SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>Набір символів атласу: ASCII 32–126, кирилиця U+0400–U+045F, Ґґ, «» – — … № × ’.</summary>
        public static string CharacterSet()
        {
            var sb = new StringBuilder();
            for (int c = 32; c <= 126; c++) sb.Append((char)c);
            for (int c = 0x0400; c <= 0x045F; c++) sb.Append((char)c);
            sb.Append("Ґґ«»–—…№×’");
            return sb.ToString();
        }

        /// <summary>TMP Settings: шрифт за замовчуванням = font (через SerializedObject). Повертає true, якщо змінив.</summary>
        public static bool SetDefaultFont(TMP_FontAsset font)
        {
            var settings = AssetDatabase.LoadAssetAtPath<Object>(SettingsPath);
            if (settings == null) return false;
            var so = new SerializedObject(settings);
            SerializedProperty prop = so.FindProperty("m_defaultFontAsset");
            if (prop.objectReferenceValue == font) return false;
            prop.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
