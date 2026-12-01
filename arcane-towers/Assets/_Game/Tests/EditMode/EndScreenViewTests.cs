// ============================================================
// Клас: EndScreenViewTests
// Відповідальність: перевіряє EndScreenView: заголовок за результатом (Victory/Defeat/Draw), рядок «Башти: a – b,  HP: x – y», причину результату
//   (E8-T8, порядок правил §1), Show/Hide вмикає корінь.
// Хто викликає / від чого залежить: Unity Test Runner; TextMeshProUGUI, Button на порожніх GameObject-ах.
// Ключові правила GDD: екран результату Victory / Defeat / Draw + Restart.
// ============================================================
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Tests
{
    public class EndScreenViewTests
    {
        [TestCase(MatchOutcome.PlayerWin, "ПЕРЕМОГА")]
        [TestCase(MatchOutcome.EnemyWin, "ПОРАЗКА")]
        [TestCase(MatchOutcome.Draw, "НІЧИЯ")]
        public void TitleFor_MapsOutcome(MatchOutcome outcome, string expected)
        {
            Assert.AreEqual(expected, EndScreenView.TitleFor(outcome));
        }

        [Test]
        public void DetailsFor_TowersAndRoundedHp()
        {
            var p = new SideSnapshot { towersDestroyedByThisSide = 1, totalStructureHp = 4200.4f, fortressAlive = true };
            var e = new SideSnapshot { towersDestroyedByThisSide = 0, totalStructureHp = 3100f, fortressAlive = true };
            Assert.AreEqual("Башти: 1 – 0,  HP: 4200 – 3100", EndScreenView.DetailsFor(p, e));
        }

        // E8-T8: причина — у порядку MatchRules.Evaluate.
        [Test]
        public void ReasonFor_FollowsRuleOrder()
        {
            var alive = new SideSnapshot { fortressAlive = true, totalStructureHp = 6000f };
            var fallen = new SideSnapshot { fortressAlive = false };
            var moreTowers = new SideSnapshot { fortressAlive = true, towersDestroyedByThisSide = 1, totalStructureHp = 3000f };
            var lessHp = new SideSnapshot { fortressAlive = true, totalStructureHp = 5000f };
            Assert.AreEqual("Ворожу фортецю зруйновано", EndScreenView.ReasonFor(MatchOutcome.PlayerWin, alive, fallen));
            Assert.AreEqual("Вашу фортецю зруйновано", EndScreenView.ReasonFor(MatchOutcome.EnemyWin, fallen, alive));
            Assert.AreEqual("Обидві фортеці зруйновано", EndScreenView.ReasonFor(MatchOutcome.Draw, fallen, fallen));
            Assert.AreEqual("Час вийшов: більше знищених башт", EndScreenView.ReasonFor(MatchOutcome.PlayerWin, moreTowers, alive));
            Assert.AreEqual("Час вийшов: більше HP споруд", EndScreenView.ReasonFor(MatchOutcome.PlayerWin, alive, lessHp));
            Assert.AreEqual("Час вийшов: башти й HP рівні", EndScreenView.ReasonFor(MatchOutcome.Draw, alive, alive));
        }

        // E8-T9: зірки як «корони»: фортеця = 3, інакше знищені башти.
        [Test]
        public void ResultStars_Earned_FortressThreeElseTowers()
        {
            var alive = new SideSnapshot { fortressAlive = true };
            var fallen = new SideSnapshot { fortressAlive = false };
            Assert.AreEqual(3, ResultStars.Earned(new SideSnapshot { fortressAlive = true }, fallen));
            Assert.AreEqual(0, ResultStars.Earned(alive, alive));
            Assert.AreEqual(2, ResultStars.Earned(new SideSnapshot { fortressAlive = true, towersDestroyedByThisSide = 2 }, alive));
        }

        [Test]
        public void Show_ActivatesRoot_Hide_Deactivates()
        {
            var root = new GameObject("EndScreen");
            TMP_Text title = new GameObject("Title").AddComponent<TextMeshProUGUI>();
            TMP_Text details = new GameObject("Details").AddComponent<TextMeshProUGUI>();
            Button restart = new GameObject("Restart").AddComponent<Button>();
            Button menu = new GameObject("Menu").AddComponent<Button>();
            EndScreenView view = root.AddComponent<EndScreenView>();
            view.Setup(root, title, details, restart, menu);
            Assert.IsFalse(view.IsShown, "після Setup прихований");
            view.Show(MatchOutcome.Draw, new SideSnapshot(), new SideSnapshot());
            Assert.IsTrue(view.IsShown);
            Assert.AreEqual("НІЧИЯ", view.Title);
            view.Hide();
            Assert.IsFalse(view.IsShown);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(title.gameObject);
            Object.DestroyImmediate(details.gameObject);
            Object.DestroyImmediate(restart.gameObject);
            Object.DestroyImmediate(menu.gameObject);
        }

        [Test]
        public void StructuresDestroyed_CountsEnemyFortress()
        {
            var winner = new SideSnapshot { fortressAlive = true, towersDestroyedByThisSide = 1 };
            var loser = new SideSnapshot { fortressAlive = false, towersDestroyedByThisSide = 0 };
            Assert.AreEqual(2, EndScreenView.StructuresDestroyed(winner, loser));   // башта + фортеця
            Assert.AreEqual(0, EndScreenView.StructuresDestroyed(loser, winner));
        }
    }
}
