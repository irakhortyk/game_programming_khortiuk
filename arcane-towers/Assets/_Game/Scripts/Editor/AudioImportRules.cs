// ============================================================
// Клас: AudioImportRules
// Відповідальність: однаково налаштовує AudioImporter для всіх кліпів у Assets/ThirdParty/: SFX (Kenney) — Decompress On Load, Force To Mono,
//   Vorbis 70 %; музика (Assets/ThirdParty/Music/) — Streaming, стерео, Vorbis 50 %, Load In Background. Самі файли не змінює; реімпорт лише там,
//   де налаштування відрізняються (ідемпотентно).
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Apply Audio Import Rules або ArenaBootstrapper.BuildArena. Лише Editor.
// Ключові правила GDD: тікет E5-T1 (параметри імпорту); §10 — звук не має гальмувати бій (короткі SFX у пам'яті, музика стрімом).
// ============================================================
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class AudioImportRules
    {
        private const string Root = "Assets/ThirdParty";
        private const string MusicFolder = Root + "/Music/";
        private const float SfxQuality = 0.7f;
        private const float MusicQuality = 0.5f;

        [MenuItem("Tools/Arcane Towers/Apply Audio Import Rules")]
        public static void ApplyMenu()
        {
            Debug.Log("AudioImportRules: реімпортовано " + Apply());
        }

        /// <summary>Проходить усі AudioClip у ThirdParty; повертає кількість реімпортованих.</summary>
        public static int Apply()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (ApplyTo(path, path.StartsWith(MusicFolder))) changed++;
            }
            return changed;
        }

        /// <summary>Правила для одного кліпу; true — якщо щось змінилось і запущено реімпорт.</summary>
        public static bool ApplyTo(string path, bool music)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return false;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            string before = Snapshot(importer, s);
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? MusicQuality : SfxQuality;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = s;
            importer.forceToMono = !music;
            importer.loadInBackground = music;
            if (Snapshot(importer, s) == before) return false;
            importer.SaveAndReimport();
            return true;
        }

        private static string Snapshot(AudioImporter importer, AudioImporterSampleSettings s)
        {
            return s.loadType + "|" + s.compressionFormat + "|" + s.quality.ToString("F2") + "|" + s.sampleRateSetting + "|" + importer.forceToMono + "|" + importer.loadInBackground;
        }
    }
}
