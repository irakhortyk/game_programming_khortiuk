// ============================================================
// Клас: EnergyBankTests
// Відповідальність: перевіряє EnergyBank: старт 5, +1 за 2 с, стеля 10, +1 за 1 с після 180 с, перехід межі 180 всередині одного кроку,
//   TrySpend без/з коштами, Whole, конструктор з MatchRulesData.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); чистий клас, без сцени.
// Ключові правила GDD: енергія max 10, старт 5, 0,5/с перші 3 хв, 1/с в останню хвилину.
// ============================================================
using ArcaneTowers.Match;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class EnergyBankTests
    {
        private const float Start = 5f;
        private const float Max = 10f;
        private const float RateNormal = 0.5f;
        private const float RateFast = 1f;
        private const float DoubleAt = 180f;
        private const float Eps = 0.001f;

        private EnergyBank _bank;

        [SetUp]
        public void SetUp()
        {
            _bank = new EnergyBank(Start, Max, RateNormal, RateFast, DoubleAt);
        }

        // Тікає seconds секунд кроками dt, починаючи з elapsed-ї секунди матчу.
        private void Run(float seconds, float dt, float elapsed)
        {
            int steps = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < steps; i++)
            {
                _bank.Tick(dt, elapsed);
                elapsed += dt;
            }
        }

        [Test]
        public void Start_Is5()
        {
            Assert.AreEqual(Start, _bank.Current, Eps);
            Assert.AreEqual(5, _bank.Whole);
            Assert.AreEqual(Max, _bank.Max, Eps);
        }

        [Test]
        public void Tick_2sAtNormalRate_Plus1()
        {
            Run(2f, 0.1f, 0f);

            Assert.AreEqual(6f, _bank.Current, Eps);
        }

        [Test]
        public void Tick_60s_NotAboveMax_AndNoChangedAfterFull()
        {
            int changedAfterFull = 0;
            _bank.Changed += v => { if (v >= Max) changedAfterFull++; };

            Run(60f, 0.5f, 0f);

            Assert.AreEqual(Max, _bank.Current, Eps);
            Assert.AreEqual(1, changedAfterFull);                     // лише момент досягнення стелі
        }

        [Test]
        public void Tick_AfterDoubleRateAt_Plus1PerSecond()
        {
            _bank.Tick(1f, DoubleAt);
            Assert.AreEqual(6f, _bank.Current, Eps);

            _bank.Tick(1f, DoubleAt + 1f);
            Assert.AreEqual(7f, _bank.Current, Eps);
        }

        [Test]
        public void Tick_CrossingDoubleRateAt_SplitsStep()
        {
            _bank.Tick(1f, DoubleAt - 0.5f);                          // 0,5 с × 0,5 + 0,5 с × 1,0 = 0,75

            Assert.AreEqual(5.75f, _bank.Current, Eps);
        }

        [Test]
        public void TrySpend_NotEnough_FalseAndUnchanged()
        {
            int changed = 0;
            _bank.Changed += v => changed++;

            Assert.IsFalse(_bank.CanAfford(6));
            Assert.IsFalse(_bank.TrySpend(6));
            Assert.AreEqual(Start, _bank.Current, Eps);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void TrySpend_Enough_SubtractsAndRaisesChanged()
        {
            float last = -1f;
            _bank.Changed += v => last = v;

            Assert.IsTrue(_bank.CanAfford(5));
            Assert.IsTrue(_bank.TrySpend(3));
            Assert.AreEqual(2f, _bank.Current, Eps);
            Assert.AreEqual(2f, last, Eps);
        }

        [Test]
        public void Whole_FloorsCurrent()
        {
            _bank.Tick(1f, 0f);                                       // 5,5

            Assert.AreEqual(5.5f, _bank.Current, Eps);
            Assert.AreEqual(5, _bank.Whole);
            Assert.IsTrue(_bank.CanAfford(5));
            Assert.IsFalse(_bank.CanAfford(6));
        }

        [Test]
        public void FromRules_UsesScriptableObjectValues()
        {
            MatchRulesData rules = ScriptableObject.CreateInstance<MatchRulesData>();
            rules.energyStart = 2f;
            rules.energyMax = 4f;
            rules.energyRateNormal = 1f;
            rules.energyRateFast = 2f;
            rules.doubleRateAt = 10f;

            var bank = new EnergyBank(rules);
            bank.Tick(1f, 0f);
            Assert.AreEqual(3f, bank.Current, Eps);
            bank.Tick(1f, 10f);
            Assert.AreEqual(4f, bank.Current, Eps);                   // 3 + 2 → стеля 4

            Object.DestroyImmediate(rules);
        }
    }
}
