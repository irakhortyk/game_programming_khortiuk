// ============================================================
// Клас: VoiceLimiterTests
// Відповідальність: перевіряє VoiceLimiter (чисте рішення про накладання): 10 запитів TowerShot за 0,05 с → зіграно ≤ maxSimultaneous; після
//   minInterval знову можна; загальний ліміт 16 голосів; OnFinished звільняє; і SoundRouting: удар за типом атакувальника, заклинання, результат, UI/критичні, панорама.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). TestArena для Unit/Tower (ForAttack).
// Ключові правила GDD: §10 — без какофонії.
// ============================================================
using ArcaneTowers.Audio;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class VoiceLimiterTests
    {
        [Test]
        public void TenTowerShotsIn50ms_PlaysAtMostMax_ThenAllowedAfterInterval()
        {
            var limiter = new VoiceLimiter();
            const int max = 4;
            const float interval = 0.08f;
            int played = 0;
            for (int i = 0; i < 10; i++)
            {
                float now = i * 0.005f;   // 10 запитів за 0,05 с
                if (limiter.CanPlay(SoundId.TowerShot, max, interval, now))
                {
                    limiter.OnStarted(SoundId.TowerShot, now);
                    played++;
                }
            }
            Assert.That(played, Is.InRange(1, max), "зіграно ≤ maxSimultaneous");
            Assert.IsFalse(limiter.CanPlay(SoundId.TowerShot, max, interval, 0.05f), "одразу після серії — ні");
            Assert.IsTrue(limiter.CanPlay(SoundId.TowerShot, max, interval, 0.05f + interval), "після minInterval — знову можна");
            Assert.IsTrue(limiter.CanPlay(SoundId.MeleeHit, max, interval, 0.05f), "інший звук не обмежений цим інтервалом");
        }

        [Test]
        public void TotalVoices_CapAt16_FreedByOnFinished()
        {
            var limiter = new VoiceLimiter();
            for (int i = 0; i < VoiceLimiter.TotalVoices; i++)
            {
                Assert.IsTrue(limiter.CanPlay(SoundId.MeleeHit, 99, 0f, i));
                limiter.OnStarted(SoundId.MeleeHit, i);
            }
            Assert.IsTrue(limiter.IsFull);
            Assert.IsFalse(limiter.CanPlay(SoundId.UiClick, 99, 0f, 100f), "17-й голос — ні");
            limiter.OnFinished(SoundId.MeleeHit);
            Assert.AreEqual(VoiceLimiter.TotalVoices - 1, limiter.ActiveTotal);
            Assert.IsTrue(limiter.CanPlay(SoundId.UiClick, 99, 0f, 100f));
        }

        [Test]
        public void Routing_Attack_Spell_Outcome_Groups_Pan()
        {
            TestArena arena = TestArena.Build();
            var melee = arena.SpawnUnit(TestData.MakeWarriorData(), Team.Player, LaneId.Left, new Vector2(-5.5f, -5f));
            var ranged = arena.SpawnUnit(TestData.MakeArcherData(), Team.Player, LaneId.Left, new Vector2(-5.5f, -6f));
            Assert.AreEqual(SoundId.MeleeHit, SoundRouting.ForAttack(melee));
            Assert.AreEqual(SoundId.ArrowShot, SoundRouting.ForAttack(ranged));
            Assert.AreEqual(SoundId.TowerShot, SoundRouting.ForAttack(arena.PlayerTowers[0]));
            Assert.IsNull(SoundRouting.ForAttack("хтось інший"));
            Assert.AreEqual(SoundId.FireballCast, SoundRouting.ForSpell(SpellEffect.Damage, false));
            Assert.AreEqual(SoundId.FireballExplode, SoundRouting.ForSpell(SpellEffect.Damage, true));
            Assert.IsNull(SoundRouting.ForSpell(SpellEffect.Heal, false));
            Assert.AreEqual(SoundId.Heal, SoundRouting.ForSpell(SpellEffect.Heal, true));
            Assert.AreEqual(SoundId.Victory, SoundRouting.ForOutcome(MatchOutcome.PlayerWin));
            Assert.AreEqual(SoundId.Defeat, SoundRouting.ForOutcome(MatchOutcome.EnemyWin));
            Assert.AreEqual(SoundId.Draw, SoundRouting.ForOutcome(MatchOutcome.Draw));
            Assert.IsTrue(SoundRouting.IsUi(SoundId.UiClick) && SoundRouting.IsUi(SoundId.Victory));
            Assert.IsFalse(SoundRouting.IsUi(SoundId.MeleeHit));
            Assert.IsTrue(SoundRouting.IsCritical(SoundId.TowerDestroyed));
            Assert.IsFalse(SoundRouting.IsCritical(SoundId.TowerShot));
            Assert.AreEqual(-0.5f, SoundRouting.Pan(-9f), 0.001f);
            Assert.AreEqual(0f, SoundRouting.Pan(0f), 0.001f);
            Assert.AreEqual(0.5f, SoundRouting.Pan(20f), 0.001f, "за межами арени — обрізано");
            arena.Destroy();
        }
    }
}
