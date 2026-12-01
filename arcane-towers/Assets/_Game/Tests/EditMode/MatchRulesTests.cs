// ============================================================
// Клас: MatchRulesTests
// Відповідальність: перевіряє MatchRules.Evaluate: пріоритет фортець над часом, нічия при двох мертвих фортецях, порівняння башт, потім HP, потім нічия.
// Хто викликає / від чого залежить: Unity Test Runner; ArcaneTowers.Match.MatchRules / SideSnapshot.
// Ключові правила GDD: §1 — фортеця → кінець одразу; після 4 хв: башти → HP → нічия.
// ============================================================
using ArcaneTowers.Match;
using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    public class MatchRulesTests
    {
        private static SideSnapshot Snap(int towersDestroyed, float hp, bool fortressAlive = true)
        {
            return new SideSnapshot { towersDestroyedByThisSide = towersDestroyed, totalStructureHp = hp, fortressAlive = fortressAlive };
        }

        [Test]
        public void PlayerFortressDead_EnemyWin()
        {
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.Evaluate(Snap(0, 3000f, false), Snap(0, 6000f), false));
        }

        [Test]
        public void EnemyFortressDead_PlayerWin()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.Evaluate(Snap(0, 6000f), Snap(0, 3000f, false), false));
        }

        [Test]
        public void BothFortressesDead_Draw_EvenIfTowersDiffer()
        {
            Assert.AreEqual(MatchOutcome.Draw, MatchRules.Evaluate(Snap(2, 3000f, false), Snap(0, 100f, false), false));
        }

        [Test]
        public void FortressBeatsTowersAndTime()
        {
            // Гравець знищив 2 башти, але його фортеця впала — програш незалежно від timeUp.
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.Evaluate(Snap(2, 3000f, false), Snap(0, 6000f), true));
        }

        [Test]
        public void NotTimeUp_FortressesAlive_None()
        {
            Assert.AreEqual(MatchOutcome.None, MatchRules.Evaluate(Snap(2, 6000f), Snap(0, 3000f), false));
        }

        [Test]
        public void TimeUp_MoreTowers_PlayerWin()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.Evaluate(Snap(1, 4500f), Snap(0, 6000f), true));
        }

        [Test]
        public void TimeUp_FewerTowers_EnemyWin()
        {
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.Evaluate(Snap(0, 6000f), Snap(1, 4500f), true));
        }

        [Test]
        public void TimeUp_EqualTowers_MoreHp_PlayerWin()
        {
            Assert.AreEqual(MatchOutcome.PlayerWin, MatchRules.Evaluate(Snap(1, 4000f), Snap(1, 3500f), true));
        }

        [Test]
        public void TimeUp_EqualTowers_LessHp_EnemyWin()
        {
            Assert.AreEqual(MatchOutcome.EnemyWin, MatchRules.Evaluate(Snap(1, 3500f), Snap(1, 4000f), true));
        }

        [Test]
        public void TimeUp_AllEqual_Draw()
        {
            Assert.AreEqual(MatchOutcome.Draw, MatchRules.Evaluate(Snap(0, 6000f), Snap(0, 6000f), true));
        }

        [Test]
        public void TimeUp_NearlyEqualHp_Draw()
        {
            // Похибка float не має давати перемогу.
            Assert.AreEqual(MatchOutcome.Draw, MatchRules.Evaluate(Snap(1, 4000f), Snap(1, 4000.00001f), true));
        }
    }
}
