// ============================================================
// Клас: HealthTests
// Відповідальність: перевіряє Health: урон, overkill, Died рівно один раз, ігнор нульового урону, Heal мертвого/понад Max, суми в подіях.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); залежить від ArcaneTowers.Core.Health. Компонент створюється на тимчасовому GameObject і знищується в TearDown.
// Ключові правила GDD: §Р6 — смерть при HP = 0; Health не викликає Destroy.
// ============================================================
using ArcaneTowers.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class HealthTests
    {
        private const float MaxHp = 100f;
        private const float Eps = 0.0001f;

        private GameObject _go;
        private Health _health;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("HealthTest");
            _health = _go.AddComponent<Health>();
            _health.Init(MaxHp);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Init_FillsToMax()
        {
            Assert.AreEqual(MaxHp, _health.Max, Eps);
            Assert.AreEqual(MaxHp, _health.Current, Eps);
            Assert.IsTrue(_health.IsAlive);
            Assert.AreEqual(1f, _health.Fraction, Eps);
        }

        [Test]
        public void TakeDamage_ReducesCurrent()
        {
            _health.TakeDamage(30f);

            Assert.AreEqual(70f, _health.Current, Eps);
            Assert.AreEqual(0.7f, _health.Fraction, Eps);
            Assert.IsTrue(_health.IsAlive);
        }

        [Test]
        public void TakeDamage_Overkill_ClampsToZeroAndKills()
        {
            _health.TakeDamage(MaxHp * 5f);

            Assert.AreEqual(0f, _health.Current, Eps);
            Assert.AreEqual(0f, _health.Fraction, Eps);
            Assert.IsFalse(_health.IsAlive);
        }

        [Test]
        public void Died_RaisedExactlyOnce()
        {
            int diedCount = 0;
            _health.Died += h => diedCount++;

            _health.TakeDamage(MaxHp);
            _health.TakeDamage(50f);
            _health.TakeDamage(50f);

            Assert.AreEqual(1, diedCount);
        }

        [Test]
        public void TakeDamage_NonPositive_Ignored()
        {
            int damagedCount = 0;
            _health.Damaged += (h, amount) => damagedCount++;

            _health.TakeDamage(0f);
            _health.TakeDamage(-5f);

            Assert.AreEqual(MaxHp, _health.Current, Eps);
            Assert.AreEqual(0, damagedCount);
        }

        [Test]
        public void Heal_OnDead_NoEffect()
        {
            int healedCount = 0;
            _health.Healed += (h, amount) => healedCount++;
            _health.TakeDamage(MaxHp);

            _health.Heal(50f);

            Assert.AreEqual(0f, _health.Current, Eps);
            Assert.IsFalse(_health.IsAlive);
            Assert.AreEqual(0, healedCount);
        }

        [Test]
        public void Heal_DoesNotExceedMax()
        {
            _health.TakeDamage(30f);

            _health.Heal(500f);

            Assert.AreEqual(MaxHp, _health.Current, Eps);
        }

        [Test]
        public void Events_CarryAppliedAmounts()
        {
            float lastDamaged = -1f;
            float lastHealed = -1f;
            _health.Damaged += (h, amount) => lastDamaged = amount;
            _health.Healed += (h, amount) => lastHealed = amount;

            _health.TakeDamage(30f);
            Assert.AreEqual(30f, lastDamaged, Eps);

            _health.Heal(500f);                       // бракувало лише 30
            Assert.AreEqual(30f, lastHealed, Eps);

            _health.TakeDamage(500f);                 // overkill: знято лише 100
            Assert.AreEqual(MaxHp, lastDamaged, Eps);
        }
    }
}
