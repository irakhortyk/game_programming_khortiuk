// ============================================================
// Клас: PauseViewTests
// Відповідальність: тести PauseView (рецензія v1.2, P1-3): пауза зупиняє час і показує затемнення, «Далі» повертає; «Меню» знімає паузу й викликає вихід.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). PauseView, UnityEngine.UI, TMP.
// Ключові правила GDD: §16 — вихід у меню без розробника.
// ============================================================
using ArcaneTowers.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Tests
{
    public class PauseViewTests
    {
        private GameObject _root;
        private GameObject _overlay;
        private PauseView _view;
        private TMP_Text _text;
        private TMP_Text _menuText;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Pause");
            _overlay = new GameObject("Overlay");
            _text = new GameObject("Text").AddComponent<TextMeshProUGUI>();
            _menuText = new GameObject("MenuText").AddComponent<TextMeshProUGUI>();
            Button pause = new GameObject("PauseButton").AddComponent<Button>();
            Button menu = new GameObject("MenuButton").AddComponent<Button>();
            foreach (GameObject go in new[] { _overlay, _text.gameObject, _menuText.gameObject, pause.gameObject, menu.gameObject }) go.transform.SetParent(_root.transform);
            _view = _root.AddComponent<PauseView>();
            _view.Setup(pause, menu, _text, _menuText, _overlay);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void PauseButton_TogglesTimeAndOverlay()
        {
            _view.Bind(() => { });
            _view.PauseButton.onClick.Invoke();
            Assert.IsTrue(_view.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(_overlay.activeSelf);
            Assert.AreEqual("Грати", _text.text);
            _view.PauseButton.onClick.Invoke();
            Assert.IsFalse(_view.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_overlay.activeSelf);
            Assert.AreEqual("Пауза", _text.text);
        }

        [Test]
        public void MenuButton_ResumesTimeBeforeLeaving()
        {
            float scaleAtMenu = -1f;
            _view.Bind(() => scaleAtMenu = Time.timeScale);
            _view.SetPaused(true);
            _view.MenuButton.onClick.Invoke();
            Assert.AreEqual(-1f, scaleAtMenu);              // перший клік — лише запит «Вийти?»
            Assert.IsTrue(_view.Confirming);
            Assert.AreEqual("Вийти?", _menuText.text);
            _view.MenuButton.onClick.Invoke();
            Assert.AreEqual(1f, scaleAtMenu);
            Assert.IsFalse(_view.Paused);
        }
    }
}
