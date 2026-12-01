// ============================================================
// Клас: AudioMixerBuilder
// Відповідальність: створює Assets/_Game/Audio/GameMixer.mixer з групами Master → Music, SFX → (Combat, UI) і expose-параметрами гучності
//   MusicVol (Music) та SfxVol (SFX). Публічного API для створення мікшера в Unity немає, тому через reflection використовуються внутрішні
//   редакторські типи UnityEditor.Audio.AudioMixerController / AudioMixerGroupController / ExposedAudioParameter — ті самі, що й меню
//   Assets → Create → Audio Mixer. Якщо внутрішнє API зміниться — чіткий виняток із інструкцією зробити мікшер вручну.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Build Audio Mixer або ArenaBootstrapper.BuildArena. Ідемпотентно: готовий мікшер
//   (усі 5 груп є) не чіпається. AudioManager (E5-T2) і налаштування гучності (E5-T3) читають групи й параметри.
// Ключові правила GDD: §10 — окрема гучність музики та ефектів; тікет E5-T1.
// ============================================================
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace ArcaneTowers.Editor
{
    public static class AudioMixerBuilder
    {
        public const string MixerPath = "Assets/_Game/Audio/GameMixer.mixer";
        public const string MusicVolume = "MusicVol";
        public const string SfxVolume = "SfxVol";
        public static readonly string[] GroupNames = { "Master", "Music", "SFX", "Combat", "UI" };
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        [MenuItem("Tools/Arcane Towers/Build Audio Mixer")]
        public static void BuildMenu()
        {
            AudioMixer mixer = BuildOrLoad();
            Debug.Log("AudioMixerBuilder: " + mixer.name + " готовий, групи: " + string.Join(", ", GroupNames));
        }

        /// <summary>Повертає готовий мікшер; створює, якщо його немає або бракує груп.</summary>
        public static AudioMixer BuildOrLoad()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null && HasAllGroups(existing))
            {
                return existing;
            }
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(MixerPath);   // частково зібраний — простіше перестворити
            }
            UnitAnimationGenerator.EnsureFolder("Assets/_Game/Audio");
            Assembly editor = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController");
            Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type exposedType = editor.GetType("UnityEditor.Audio.ExposedAudioParameter");
            if (controllerType == null || groupType == null || exposedType == null)
            {
                throw new InvalidOperationException("AudioMixerBuilder: внутрішнє API Unity змінилося. Створи мікшер вручну: Assets → Create → Audio Mixer → " + MixerPath
                    + ", групи Music, SFX/Combat, SFX/UI, expose Volume груп Music і SFX як MusicVol і SfxVol.");
            }
            object controller = controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
            object music = AddGroup(controllerType, controller, master, "Music");
            object sfx = AddGroup(controllerType, controller, master, "SFX");
            AddGroup(controllerType, controller, sfx, "Combat");
            AddGroup(controllerType, controller, sfx, "UI");
            Expose(controllerType, groupType, exposedType, controller, music, MusicVolume);
            Expose(controllerType, groupType, exposedType, controller, sfx, SfxVolume);
            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        /// <summary>Чи є в мікшері всі групи з GroupNames.</summary>
        public static bool HasAllGroups(AudioMixer mixer)
        {
            foreach (string name in GroupNames)
            {
                if (mixer.FindMatchingGroups(name).Length == 0) return false;
            }
            return true;
        }

        // CreateNewGroup(name, storeUndo) + AddChildToParent(child, parent) — так робить вікно Audio Mixer.
        private static object AddGroup(Type controllerType, object controller, object parent, string name)
        {
            object group = controllerType.GetMethod("CreateNewGroup", Any, null, new[] { typeof(string), typeof(bool) }, null)
                .Invoke(controller, new object[] { name, false });
            controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, parent });
            return group;
        }

        // Expose Volume групи: GUID параметра гучності → у масив exposedParameters з ім'ям.
        private static void Expose(Type controllerType, Type groupType, Type exposedType, object controller, object group, string name)
        {
            object guid = groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
            object parameter = Activator.CreateInstance(exposedType);
            exposedType.GetField("guid", Any).SetValue(parameter, guid);
            exposedType.GetField("name", Any).SetValue(parameter, name);
            PropertyInfo exposedProp = controllerType.GetProperty("exposedParameters", Any);
            var old = (Array)exposedProp.GetValue(controller);
            Array next = Array.CreateInstance(exposedType, old.Length + 1);
            Array.Copy(old, next, old.Length);
            next.SetValue(parameter, old.Length);
            exposedProp.SetValue(controller, next);
        }
    }
}
