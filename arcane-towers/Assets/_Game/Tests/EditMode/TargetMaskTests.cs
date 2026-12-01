// ============================================================
// Клас: TargetMaskTests
// Відповідальність: перевіряє TargetMaskUtil.Allows для масок Воїна, Голема й Лучника проти кожного типу цілі.
// Хто викликає / від чого залежить: Unity Test Runner; залежить від ArcaneTowers.Core.TargetMask/TargetKind.
// Ключові правила GDD: §Р5 — Воїн: Ground|Building; Голем: лише Building; Лучник: усі три.
// ============================================================
using ArcaneTowers.Core;
using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    public class TargetMaskTests
    {
        private const TargetMask Warrior = TargetMask.Ground | TargetMask.Building;
        private const TargetMask Golem = TargetMask.Building;
        private const TargetMask Archer = TargetMask.All;

        [TestCase(Warrior, TargetKind.Ground, true)]
        [TestCase(Warrior, TargetKind.Air, false)]
        [TestCase(Warrior, TargetKind.Building, true)]
        [TestCase(Golem, TargetKind.Ground, false)]
        [TestCase(Golem, TargetKind.Air, false)]
        [TestCase(Golem, TargetKind.Building, true)]
        [TestCase(Archer, TargetKind.Ground, true)]
        [TestCase(Archer, TargetKind.Air, true)]
        [TestCase(Archer, TargetKind.Building, true)]
        public void Allows_MatchesGddRule(TargetMask mask, TargetKind kind, bool expected)
        {
            Assert.AreEqual(expected, TargetMaskUtil.Allows(mask, kind));
        }

        [Test]
        public void None_AllowsNothing()
        {
            Assert.IsFalse(TargetMaskUtil.Allows(TargetMask.None, TargetKind.Ground));
            Assert.IsFalse(TargetMaskUtil.Allows(TargetMask.None, TargetKind.Air));
            Assert.IsFalse(TargetMaskUtil.Allows(TargetMask.None, TargetKind.Building));
        }
    }
}
