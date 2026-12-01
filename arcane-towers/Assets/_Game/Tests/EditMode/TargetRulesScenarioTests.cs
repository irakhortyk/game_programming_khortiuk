// ============================================================
// Клас: TargetRulesScenarioTests
// Відповідальність: сценарії §Р5 на TargetSelector із масками з реальних UnitData-асетів: Воїн поряд із Дроном і баштою → башта; Голем поряд з Воїном і баштою → башта;
//   Лучник поряд з Дроном → Дрон; Воїн сам на сам із Дроном → цілі немає.
// Хто викликає / від чого залежить: Unity Test Runner; TargetSelector, FakeTarget, AssetDatabase (Data/Units).
// Ключові правила GDD: §Р5 — поведінку визначає лише TargetMask/kind, без спецкоду під тип.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class TargetRulesScenarioTests
    {
        private static readonly Vector2 Self = Vector2.zero;

        private static UnitData Unit(string file) => AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/" + file + ".asset");

        private static FakeTarget Drone(int id, Vector2 pos) => new FakeTarget(id, Team.Enemy, TargetKind.Air, pos, 0.35f);
        private static FakeTarget Warrior(int id, Vector2 pos) => new FakeTarget(id, Team.Enemy, TargetKind.Ground, pos, 0.35f);
        private static FakeTarget Tower(int id, Vector2 pos) => new FakeTarget(id, Team.Enemy, TargetKind.Building, pos, 0.75f);

        private static ITargetable Pick(UnitData attacker, params FakeTarget[] candidates)
        {
            return TargetSelector.FindBest(Self, Team.Player, attacker.targets, attacker.sightRange, new List<ITargetable>(candidates));
        }

        [Test]
        public void Warrior_NearDroneAndTower_PicksTower()
        {
            FakeTarget tower = Tower(2, new Vector2(0f, 3f));
            Assert.AreSame(tower, Pick(Unit("Warrior"), Drone(1, new Vector2(0f, 1f)), tower));
        }

        [Test]
        public void Golem_NearWarriorAndTower_PicksTower()
        {
            FakeTarget tower = Tower(2, new Vector2(0f, 3f));
            Assert.AreSame(tower, Pick(Unit("Golem"), Warrior(1, new Vector2(0f, 1f)), tower));
        }

        [Test]
        public void Archer_NearDrone_PicksDrone()
        {
            FakeTarget drone = Drone(1, new Vector2(0f, 2f));
            Assert.AreSame(drone, Pick(Unit("Archer"), drone));
        }

        [Test]
        public void Warrior_AloneWithDrone_NoTarget()
        {
            Assert.IsNull(Pick(Unit("Warrior"), Drone(1, new Vector2(0f, 1f))));
        }

        [Test]
        public void Drone_NearWarrior_PicksWarrior()
        {
            FakeTarget warrior = Warrior(1, new Vector2(0f, 2f));
            Assert.AreSame(warrior, Pick(Unit("Drone"), warrior));
        }
    }
}
