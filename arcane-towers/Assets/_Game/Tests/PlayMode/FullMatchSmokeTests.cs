// ============================================================
// Клас: FullMatchSmokeTests
// Відповідальність: єдиний PlayMode-тест (E6-T3): завантажує Arena, тисне «Легко» і «Грати», на timeScale 10 чекає MatchEnded (≤ 60 реальних с),
//   перевіряє екран результату, тисне «Ще раз» і перевіряє, що новий матч стартував: таймер 240 («4:00»), енергія 5, у реєстрі лише 6 споруд.
// Хто викликає / від чого залежить: Unity Test Runner (PlayMode, збірка _Game.PlayModeTests); сцена Arena з Build Settings, ArenaInstaller, UIManager,
//   StartPanelView/EndScreenView (кнопки через onClick.Invoke), GameEvents.MatchEnded, MatchSettings. FindAnyObjectByType — лише тут, у тесті
//   (у runtime-логіці заборонено CLAUDE.md).
// Ключові правила GDD: §16 — запустити гру → зіграти матч проти ШІ → побачити результат → новий матч без розробника.
// ============================================================
using System.Collections;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.PlayModeTests
{
    public class FullMatchSmokeTests
    {
        private const string SceneName = "Arena";
        private const float TimeScale = 10f;
        private const float RealTimeout = 60f;       // реальних секунд на матч (240 ігрових с при ×10 = 24 с)
        private const int EasyIndex = 0;             // порядок кнопок меню: Легко, Нормально, Складно
        private const float TransitionTimeout = 5f;  // реальних с на затемнення переходу (E8-T5: ScreenFader, unscaled 0,3 с туди й назад)

        private bool _ended;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            MatchSettings.Clear();                   // щоб Start показав меню, а не стартував «Restart»
            Application.runInBackground = true;      // Editor без фокусу інакше не крутить кадри
            yield return SceneManager.LoadSceneAsync(SceneName);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            MatchSettings.Clear();
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FullMatchSmoke()
        {
            ArenaInstaller installer = Object.FindAnyObjectByType<ArenaInstaller>();
            UIManager ui = Object.FindAnyObjectByType<UIManager>();
            Assert.IsNotNull(installer, "у сцені Arena немає ArenaInstaller");
            Assert.IsNotNull(ui, "у сцені Arena немає UIManager");
            Assert.IsTrue(ui.StartPanel.IsShown, "до вибору рівня показане меню");
            Assert.AreEqual(MatchState.Ready, installer.Game.State);

            ui.StartPanel.LevelButton(EasyIndex).onClick.Invoke();
            ui.StartPanel.PlayButton.onClick.Invoke();
            float playDeadline = Time.realtimeSinceStartup + TransitionTimeout;   // старт — посеред затемнення
            while (installer.Game.State != MatchState.Playing && Time.realtimeSinceStartup < playDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(MatchState.Playing, installer.Game.State);
            Assert.IsFalse(ui.StartPanel.IsShown);

            _ended = false;
            GameEvents.MatchEnded += OnEnded;
            Time.timeScale = TimeScale;
            float deadline = Time.realtimeSinceStartup + RealTimeout;
            while (!_ended && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Time.timeScale = 1f;
            Assert.IsTrue(_ended, "матч не завершився за " + RealTimeout + " реальних с (ігрових: " + installer.Game.Elapsed.ToString("F1") + ")");
            Assert.AreEqual(MatchState.Ended, installer.Game.State);
            Assert.AreNotEqual(MatchOutcome.None, installer.Game.Outcome);
            Assert.IsTrue(ui.EndScreen.IsShown, "екран результату");
            Assert.AreEqual(EndScreenView.TitleFor(installer.Game.Outcome), ui.EndScreen.Title);
            Debug.Log("FullMatchSmoke: " + installer.Game.Outcome + " за " + installer.Game.Elapsed.ToString("F1") + " с; " + ui.EndScreen.Details);

            Time.timeScale = 0f;                     // щоб перший кадр нового матчу не зрушив таймер із 240
            ui.EndScreen.RestartButton.onClick.Invoke();
            ArenaInstaller restarted = null;
            float reloadDeadline = Time.realtimeSinceStartup + TransitionTimeout;   // перезавантаження — посеред затемнення
            while (Time.realtimeSinceStartup < reloadDeadline && (restarted == null || restarted == installer || restarted.Game == null))
            {
                yield return null;
                restarted = Object.FindAnyObjectByType<ArenaInstaller>();
            }
            yield return null;                       // LateUpdate HUD після Start нової сцени
            Assert.IsNotNull(restarted, "сцена не перезавантажилась");
            Assert.AreNotSame(installer, restarted, "сцена перезавантажена, об'єкти нові");
            Assert.AreEqual(MatchState.Playing, restarted.Game.State, "Restart стартує той самий рівень без меню");
            Assert.AreEqual(240f, restarted.Game.TimeLeft, 1e-3f);
            Assert.AreEqual("4:00", Object.FindAnyObjectByType<UIManager>().Timer.Text);
            Assert.AreEqual(5f, restarted.Game.Player.Energy.Current, 1e-3f);
            Assert.AreEqual(6, UnitRegistry.All.Count, "після Restart у реєстрі лише споруди");
        }

        private void OnEnded(MatchOutcome outcome)
        {
            _ended = true;
        }
    }
}
