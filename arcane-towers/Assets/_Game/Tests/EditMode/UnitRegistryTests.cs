// ============================================================
// Клас: UnitRegistryTests
// Відповідальність: перевіряє UnitRegistry: Register (без дублікатів), Unregister, Enemies(team), Clear.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); FakeTarget. Реєстр статичний, тому Clear() у SetUp і TearDown.
// Ключові правила GDD: §Р5 — реєстр лише постачає кандидатів, фільтрує TargetSelector.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class UnitRegistryTests
    {
        [SetUp]
        public void SetUp()
        {
            UnitRegistry.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            UnitRegistry.Clear();
        }

        private static FakeTarget Make(int id, Team team)
        {
            return new FakeTarget(id, team, TargetKind.Ground, Vector2.zero);
        }

        [Test]
        public void Register_AddsOnce_IgnoresDuplicateAndNull()
        {
            FakeTarget a = Make(1, Team.Player);

            UnitRegistry.Register(a);
            UnitRegistry.Register(a);
            UnitRegistry.Register(null);

            Assert.AreEqual(1, UnitRegistry.All.Count);
            Assert.AreSame(a, UnitRegistry.All[0]);
        }

        [Test]
        public void Unregister_Removes()
        {
            FakeTarget a = Make(1, Team.Player);
            FakeTarget b = Make(2, Team.Enemy);
            UnitRegistry.Register(a);
            UnitRegistry.Register(b);

            UnitRegistry.Unregister(a);

            Assert.AreEqual(1, UnitRegistry.All.Count);
            Assert.AreSame(b, UnitRegistry.All[0]);
        }

        [Test]
        public void Enemies_ReturnsOnlyOppositeTeam()
        {
            UnitRegistry.Register(Make(1, Team.Player));
            UnitRegistry.Register(Make(2, Team.Enemy));
            UnitRegistry.Register(Make(3, Team.Enemy));

            List<ITargetable> enemies = new List<ITargetable>(UnitRegistry.Enemies(Team.Player));

            Assert.AreEqual(2, enemies.Count);
            Assert.AreEqual(Team.Enemy, enemies[0].Team);
            Assert.AreEqual(Team.Enemy, enemies[1].Team);
        }

        [Test]
        public void Clear_Empties()
        {
            UnitRegistry.Register(Make(1, Team.Player));

            UnitRegistry.Clear();

            Assert.AreEqual(0, UnitRegistry.All.Count);
        }
    }
}
