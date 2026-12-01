// ============================================================
// Клас: SoundLibraryCreator
// Відповідальність: створює/оновлює Data/Audio/SoundLibrary.asset: для кожного SoundId — кліпи Kenney за шаблоном імені (prefix + цифри),
//   гучність, розкид висоти, ліміти накладання; музика — Music/Thatched_Villagers.mp3 і Five_Armies.mp3. Єдине місце з вибором звуків.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Create Sound Library або ArenaBootstrapper.BuildArena. Потрібні розпаковані паки
//   Assets/ThirdParty/Kenney_{RpgAudio,ImpactSounds,UiAudio,MusicJingles}/Audio і Assets/ThirdParty/Music. Лише Editor.
// Ключові правила GDD: §10 — обов'язкові звуки; тікет E5-T1 — SoundId → варіанти, volume, pitchJitter, maxSimultaneous, minInterval.
// ============================================================
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ArcaneTowers.Audio;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SoundLibraryCreator
    {
        public const string LibraryPath = "Assets/_Game/Data/Audio/SoundLibrary.asset";
        public const string MusicSetPath = "Assets/_Game/Data/Audio/MusicSet.asset";
        private const string Rpg = "Assets/ThirdParty/Kenney_RpgAudio/Audio";
        private const string Impact = "Assets/ThirdParty/Kenney_ImpactSounds/Audio";
        private const string Ui = "Assets/ThirdParty/Kenney_UiAudio/Audio";
        private const string Jingles = "Assets/ThirdParty/Kenney_MusicJingles/Audio";
        private const string Music = "Assets/ThirdParty/Music/";

        [MenuItem("Tools/Arcane Towers/Create Sound Library")]
        public static void CreateOrUpdateMenu()
        {
            SoundLibrary lib = CreateOrUpdate();
            Debug.Log("SoundLibraryCreator: " + lib.entries.Count + " записів → " + LibraryPath);
        }

        /// <summary>Заповнює бібліотеку заново (ідемпотентно). Повертає асет.</summary>
        public static SoundLibrary CreateOrUpdate()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib == null)
            {
                UnitAnimationGenerator.EnsureFolder("Assets/_Game/Data/Audio");
                lib = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.entries.Clear();
            // Бій (CC0 Kenney): prefix + цифри → усі варіанти серії.
            lib.entries.Add(Sfx(SoundId.CardPlayed, Rpg, "bookFlip", 0.8f));
            lib.entries.Add(Sfx(SoundId.Deploy, Impact, "footstep_grass_", 0.7f));
            lib.entries.Add(Sfx(SoundId.MeleeHit, Impact, "impactMetal_medium_", 0.8f));
            lib.entries.Add(Sfx(SoundId.ArrowShot, Rpg, "drawKnife", 0.6f));
            lib.entries.Add(Sfx(SoundId.ArrowHit, Impact, "impactWood_light_", 0.7f));
            lib.entries.Add(Sfx(SoundId.FireballCast, Rpg, "cloth", 0.8f));
            lib.entries.Add(Sfx(SoundId.FireballExplode, Impact, "impactMining_", 1f));
            lib.entries.Add(Sfx(SoundId.TowerShot, Impact, "impactPunch_medium_", 0.6f));
            lib.entries.Add(Sfx(SoundId.TowerDestroyed, Impact, "impactPlate_heavy_", 1f));
            lib.entries.Add(Sfx(SoundId.UnitDeath, Impact, "impactSoft_heavy_", 0.7f));
            lib.entries.Add(Sfx(SoundId.UiClick, Ui, "click", 0.8f));
            lib.entries.Add(Sfx(SoundId.Denied, Rpg, "metalLatch", 0.8f));
            // Джингли й «магія»: один кліп, без розкиду, не накладати. Вибір прослухати в E5-T2.
            lib.entries.Add(Jingle(SoundId.Heal, "jingles_PIZZI00", 0.7f));
            lib.entries.Add(Jingle(SoundId.Victory, "jingles_STEEL00", 1f));
            lib.entries.Add(Jingle(SoundId.Defeat, "jingles_STEEL16", 1f));
            lib.entries.Add(Jingle(SoundId.Draw, "jingles_NES00", 1f));
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        /// <summary>Data/Audio/MusicSet.asset: меню = бойовий трек тихо (0,5), бій — «Thatched Villagers», остання хвилина — «Five Armies»; фейди 2 с / 1 с.</summary>
        public static MusicSet CreateOrUpdateMusicSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<MusicSet>(MusicSetPath);
            if (set == null)
            {
                UnitAnimationGenerator.EnsureFolder("Assets/_Game/Data/Audio");
                set = ScriptableObject.CreateInstance<MusicSet>();
                AssetDatabase.CreateAsset(set, MusicSetPath);
            }
            set.battleTrack = AssetDatabase.LoadAssetAtPath<AudioClip>(Music + "Thatched_Villagers.mp3");
            set.menuTrack = set.battleTrack;
            set.finalTrack = AssetDatabase.LoadAssetAtPath<AudioClip>(Music + "Five_Armies.mp3");
            set.fade = 2f;
            set.endFade = 1f;
            set.menuVolume = 0.5f;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        private static SoundEntry Sfx(SoundId id, string folder, string prefix, float volume)
        {
            return new SoundEntry { id = id, variants = Clips(folder, prefix), volume = volume, pitchJitter = 0.06f, maxSimultaneous = 4, minInterval = 0.04f };
        }

        private static SoundEntry Jingle(SoundId id, string name, float volume)
        {
            return new SoundEntry { id = id, variants = Clips(Jingles, name), volume = volume, pitchJitter = 0f, maxSimultaneous = 1, minInterval = 0.5f };
        }

        /// <summary>Усі кліпи папки з іменем ^prefix\d*$ (cloth → cloth1..4, але не clothBelt), відсортовані за іменем.</summary>
        public static AudioClip[] Clips(string folder, string prefix)
        {
            var regex = new Regex("^" + Regex.Escape(prefix) + @"\d*$");
            var list = new List<AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip != null && regex.IsMatch(clip.name)) list.Add(clip);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (list.Count == 0) Debug.LogWarning("SoundLibraryCreator: немає кліпів " + prefix + " у " + folder);
            return list.ToArray();
        }
    }
}
