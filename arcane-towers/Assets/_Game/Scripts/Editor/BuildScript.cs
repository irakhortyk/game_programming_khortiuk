// ============================================================
// Клас: BuildScript
// Відповідальність: збирає Windows x64 Standalone (`Build/Windows/ArcaneTowers.exe`) лише зі сценою Arena через BuildPipeline.BuildPlayer; перед цим
//   застосовує Player Settings гри (назва, 1920×1080 Windowed, Run In Background, іконка-замок Tiny Swords; splash — за замовчуванням).
//   Друкує підсумок: результат, розмір, час, кількість помилок/попереджень білду.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build Windows / Apply Player Settings; CLI при закритому Editor-і:
//   `unity build . --target StandaloneWindows64 --output-path Build/Windows/ArcaneTowers.exe --execute-method ArcaneTowers.Editor.BuildScript.BuildWindows`
//   (шлях приходить аргументом `-buildOutput`). Іконку малює CardIconBuilder.WriteIcon. Лише Editor.
// Ключові правила GDD: §Р8 — білд при закритому Editor-і або з Editor-а; §16 — гра запускається без Unity.
// ============================================================
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class BuildScript
    {
        public const string ScenePath = "Assets/_Game/Scenes/Arena.unity";
        public const string DefaultOutput = "Build/Windows/ArcaneTowers.exe";
        public const string IconPath = "Assets/_Game/Art/Icon/AppIcon.png";
        private const string IconSource = "Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Buildings/Castle/Castle_Blue.png";
        private const string OutputArg = "-buildOutput";
        private const int Width = 1920;
        private const int Height = 1080;

        [MenuItem("Tools/Arcane Towers/Build Windows")]
        public static void BuildWindowsMenu()
        {
            BuildWindows();
        }

        /// <summary>Entry point для CLI: шлях із `-buildOutput <path>` або типовий; у batch mode при невдачі завершує Editor з кодом 1.</summary>
        public static void BuildWindows()
        {
            string output = OutputFromArgs() ?? DefaultOutput;
            BuildReport report = Build(output);
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Застосовує Player Settings і збирає StandaloneWindows64 у output (лише сцена Arena). Повертає звіт білду.</summary>
        public static BuildReport Build(string output)
        {
            ApplyPlayerSettings();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            string line = "BuildScript: " + s.result + " → " + s.outputPath + ", " + (s.totalSize / (1024f * 1024f)).ToString("F1") + " МБ, "
                + s.totalTime.TotalSeconds.ToString("F0") + " с, помилок " + s.totalErrors + ", попереджень " + s.totalWarnings;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line);
            }
            return report;
        }

        /// <summary>Player Settings гри (E6-T4): назва, 1920×1080 Windowed, Run In Background, іконка-замок. Splash лишається типовим. Ідемпотентно.</summary>
        [MenuItem("Tools/Arcane Towers/Apply Player Settings")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Student";
            PlayerSettings.productName = "Arcane Towers";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = Width;
            PlayerSettings.defaultScreenHeight = Height;
            PlayerSettings.defaultIsNativeResolution = false;      // вікно саме 1920×1080, а не розмір екрана
            PlayerSettings.runInBackground = true;
            Texture2D icon = GetOrCreateIcon();
            int count = PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown, IconKind.Any).Length;   // «Default Icon» — для всіх платформ
            var icons = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                icons[i] = icon;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, icons, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        // Іконка 128×128: замок Tiny Swords (CC0) на прозорому тлі — тим самим кодом, що й іконки карт. Існує — не перемальовує.
        private static Texture2D GetOrCreateIcon()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (existing != null)
            {
                return existing;
            }
            var castle = AssetDatabase.LoadAssetAtPath<Sprite>(IconSource);
            UnitAnimationGenerator.EnsureFolder(Path.GetDirectoryName(IconPath).Replace('\\', '/'));
            CardIconBuilder.WriteIcon(castle, Color.white, IconPath);
            AssetDatabase.ImportAsset(IconPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        // `unity build … --execute-method` передає вихідний шлях як `-buildOutput <path>`; без нього — DefaultOutput.
        private static string OutputFromArgs()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == OutputArg)
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }
}
