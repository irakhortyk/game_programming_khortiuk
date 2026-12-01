// ============================================================
// Клас: BattleLoopTests
// Відповідальність: перевіряє BattleLoop.Step: порядок реєстрації, dt доходить до Tick, без дублікатів, безпечне Unregister зсередини Tick.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); тимчасовий GameObject із BattleLoop; простий фейковий ITickable усередині файлу.
// Ключові правила GDD: §Р3 — детермінований порядок кроку.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class BattleLoopTests
    {
        // Записує порядок і суму dt; за бажанням знімає себе з циклу під час Tick.
        private class Probe : ITickable
        {
            public readonly string Name;
            public readonly List<string> Log;
            public float TotalDt;
            public BattleLoop RemoveFrom;

            public Probe(string name, List<string> log)
            {
                Name = name;
                Log = log;
            }

            public void Tick(float dt)
            {
                TotalDt += dt;
                Log.Add(Name);
                if (RemoveFrom != null)
                {
                    RemoveFrom.Unregister(this);
                }
            }
        }

        private GameObject _go;
        private BattleLoop _loop;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Loop");
            _loop = _go.AddComponent<BattleLoop>();
            _log = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Step_TicksInRegistrationOrder_WithDt()
        {
            var a = new Probe("A", _log);
            var b = new Probe("B", _log);
            _loop.Register(b);
            _loop.Register(a);
            _loop.Register(b);                        // дублікат ігнорується

            _loop.Step(0.5f);

            Assert.AreEqual(new[] { "B", "A" }, _log);
            Assert.AreEqual(0.5f, a.TotalDt, 0.0001f);
            Assert.AreEqual(2, _loop.Count);
        }

        [Test]
        public void Unregister_InsideTick_IsSafeAndAppliedAfterStep()
        {
            var self = new Probe("Self", _log) { RemoveFrom = _loop };
            var other = new Probe("Other", _log);
            _loop.Register(self);
            _loop.Register(other);

            _loop.Step(0.1f);
            _loop.Step(0.1f);

            Assert.AreEqual(new[] { "Self", "Other", "Other" }, _log);
            Assert.AreEqual(1, _loop.Count);
        }

        [Test]
        public void Unregister_OutsideStep_RemovesImmediately()
        {
            var a = new Probe("A", _log);
            _loop.Register(a);

            _loop.Unregister(a);

            Assert.AreEqual(0, _loop.Count);
        }
    }
}
