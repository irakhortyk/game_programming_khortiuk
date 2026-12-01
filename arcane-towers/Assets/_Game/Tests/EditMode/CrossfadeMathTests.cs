// ============================================================
// Клас: CrossfadeMathTests
// Відповідальність: перевіряє чисту математику звуку: Crossfade.Volumes — межі (1,0)/(0,1) і сума квадратів ≈ 1 на всьому проміжку; VolumeMath —
//   1 → 0 дБ, 0,5 → ≈ −6 дБ, 0 → −80 дБ, обернена функція; ключі повзунків збігаються з expose-параметрами мікшера; GameManager кидає
//   FinalMinuteStarted рівно один раз на порозі 180 с.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). TestArena + GameManager для події.
// Ключові правила GDD: §10 — динамічна музика в останню хвилину; енергія ×2 зі 180-ї с.
// ============================================================
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Editor;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class CrossfadeMathTests
    {
        [Test]
        public void Volumes_EqualPower_SumOfSquaresIsOne()
        {
            Crossfade.Volumes(0f, out float a0, out float b0);
            Assert.AreEqual(1f, a0, 1e-5f);
            Assert.AreEqual(0f, b0, 1e-5f);
            Crossfade.Volumes(1f, out float a1, out float b1);
            Assert.AreEqual(0f, a1, 1e-5f);
            Assert.AreEqual(1f, b1, 1e-5f);
            for (float t = 0f; t <= 1.0001f; t += 0.1f)
            {
                Crossfade.Volumes(t, out float a, out float b);
                Assert.AreEqual(1f, a * a + b * b, 1e-4f, "t=" + t);
                Assert.That(a, Is.InRange(0f, 1f));
                Assert.That(b, Is.InRange(0f, 1f));
            }
            Crossfade.Volumes(5f, out float over, out float overIn);
            Assert.AreEqual(0f, over, 1e-5f, "t > 1 обрізається");
            Assert.AreEqual(1f, overIn, 1e-5f);
        }

        [Test]
        public void VolumeMath_LinearDecibels_RoundTrip()
        {
            Assert.AreEqual(0f, VolumeMath.LinearToDecibels(1f), 1e-4f);
            Assert.AreEqual(-6.02f, VolumeMath.LinearToDecibels(0.5f), 0.01f);
            Assert.AreEqual(VolumeMath.SilenceDb, VolumeMath.LinearToDecibels(0f));
            Assert.AreEqual(0.5f, VolumeMath.DecibelsToLinear(VolumeMath.LinearToDecibels(0.5f)), 1e-4f);
            Assert.AreEqual(0f, VolumeMath.DecibelsToLinear(VolumeMath.SilenceDb));
            Assert.AreEqual(AudioMixerBuilder.MusicVolume, VolumeSettingsView.MusicKey, "ключ повзунка = параметр мікшера");
            Assert.AreEqual(AudioMixerBuilder.SfxVolume, VolumeSettingsView.SfxKey);
        }

        [Test]
        public void GameManager_RaisesFinalMinuteStarted_OnceAt180()
        {
            TestArena arena = TestArena.Build();
            MatchRulesData rules = TestData.MakeRules(5f);
            var gm = arena.Root.AddComponent<GameManager>();
            gm.Init(rules, arena.Context, arena.Loop, arena.Deck, arena.Deck, 1);
            int raised = 0;
            GameEvents.FinalMinuteStarted += () => raised++;
            gm.StartMatch();
            gm.Tick(179f);
            Assert.AreEqual(0, raised, "до 180 с події немає");
            gm.Tick(2f);
            Assert.AreEqual(1, raised, "на порозі — рівно один раз");
            gm.Tick(10f);
            gm.Tick(10f);
            Assert.AreEqual(1, raised, "повторно не кидається");
            Assert.IsTrue(gm.IsDoubleRate);
            GameEvents.ClearAll();
            Object.DestroyImmediate(rules);
            arena.Destroy();
        }
    }
}
