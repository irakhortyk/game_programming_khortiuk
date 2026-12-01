// ============================================================
// Клас: SoundLibraryTests
// Відповідальність: перевіряє E5-T1 у стані репозиторію: SoundLibrary.asset має запис із ≥ 1 кліпом для кожного SoundId, розумні параметри
//   (гучність 0–1, maxSimultaneous ≥ 1), обидва музичні треки; GameMixer.mixer має групи Master/Music/SFX/Combat/UI і expose-параметри MusicVol, SfxVol.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). Читає AssetDatabase, нічого не змінює.
// Ключові правила GDD: §10 — звук для кожної події бою; окрема гучність музики й ефектів.
// ============================================================
using System;
using ArcaneTowers.Audio;
using ArcaneTowers.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Audio;

namespace ArcaneTowers.Tests
{
    public class SoundLibraryTests
    {
        [Test]
        public void Library_HasClipsForEverySoundId()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryCreator.LibraryPath);
            Assert.IsNotNull(lib, "немає SoundLibrary.asset — Tools → Arcane Towers → Create Sound Library");
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                SoundEntry e = lib.Get(id);
                Assert.IsNotNull(e, id + ": немає запису");
                Assert.IsTrue(lib.HasClips(id), id + ": немає кліпів");
                Assert.That(e.volume, Is.InRange(0.05f, 1f), id + " volume");
                Assert.GreaterOrEqual(e.maxSimultaneous, 1, id + " maxSimultaneous");
                Assert.GreaterOrEqual(e.minInterval, 0f, id + " minInterval");
            }
            var music = AssetDatabase.LoadAssetAtPath<MusicSet>(SoundLibraryCreator.MusicSetPath);
            Assert.IsNotNull(music, "немає MusicSet.asset");
            Assert.IsNotNull(music.battleTrack, "battleTrack");
            Assert.IsNotNull(music.finalTrack, "finalTrack");
            Assert.AreEqual(music.battleTrack, music.menuTrack, "меню — той самий бойовий трек, тихіше");
            Assert.AreNotEqual(music.battleTrack, music.finalTrack);
            Assert.Greater(music.fade, 0f);
        }

        [Test]
        public void Mixer_HasGroupsAndExposedVolumes()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerBuilder.MixerPath);
            Assert.IsNotNull(mixer, "немає GameMixer.mixer — Tools → Arcane Towers → Build Audio Mixer");
            // FindMatchingGroups шукає за шляхом (Master/SFX/UI), тому рахуємо групи з точною назвою.
            foreach (string group in AudioMixerBuilder.GroupNames)
                Assert.AreEqual(1, CountNamed(mixer, group), "група " + group);
            Assert.IsTrue(mixer.GetFloat(AudioMixerBuilder.MusicVolume, out float music), "параметр MusicVol");
            Assert.IsTrue(mixer.GetFloat(AudioMixerBuilder.SfxVolume, out float sfx), "параметр SfxVol");
            Assert.AreEqual(0f, music, 0.001f, "гучність за замовчуванням 0 дБ");
            Assert.AreEqual(0f, sfx, 0.001f);
        }

        private static int CountNamed(AudioMixer mixer, string name)
        {
            int n = 0;
            foreach (AudioMixerGroup g in mixer.FindMatchingGroups(name))
                if (g.name == name) n++;
            return n;
        }

        [Test]
        public void Clips_PrefixMatchesSeriesOnly()
        {
            var cloth = SoundLibraryCreator.Clips("Assets/ThirdParty/Kenney_RpgAudio/Audio", "cloth");
            Assert.AreEqual(4, cloth.Length, "cloth1..4 без clothBelt");
            var clicks = SoundLibraryCreator.Clips("Assets/ThirdParty/Kenney_UiAudio/Audio", "click");
            Assert.AreEqual(5, clicks.Length, "click1..5 без mouseclick1");
        }
    }
}
