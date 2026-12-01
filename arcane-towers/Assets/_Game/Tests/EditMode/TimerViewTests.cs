// ============================================================
// Клас: TimerViewTests
// Відповідальність: перевіряє TimerView.Format («4:00», «3:59», «0:00», від'ємне → «0:00») і Show (суфікс «×2» + інший колір в останню хвилину;
//   E8-T7: стрічка змінює спрайт на червоний і назад).
// Хто викликає / від чого залежить: Unity Test Runner; TextMeshProUGUI на порожньому GameObject (TMP Essentials імпортовано).
// Ключові правила GDD: матч 4:00; зі 180-ї с енергія ×2.
// ============================================================
using ArcaneTowers.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Tests
{
    public class TimerViewTests
    {
        [TestCase(240f, "4:00")]
        [TestCase(239.5f, "3:59")]
        [TestCase(61f, "1:01")]
        [TestCase(0.4f, "0:00")]
        [TestCase(-1f, "0:00")]
        public void Format_MinutesAndSeconds(float timeLeft, string expected)
        {
            Assert.AreEqual(expected, TimerView.Format(timeLeft));
        }

        [Test]
        public void Show_LastMinute_AddsSuffixAndTurnsRed()
        {
            var go = new GameObject("Timer");
            TMP_Text text = go.AddComponent<TextMeshProUGUI>();
            TimerView view = go.AddComponent<TimerView>();
            view.Setup(text);
            view.Show(200f, false);
            Assert.AreEqual("3:20", view.Text);
            Color normal = text.color;                 // звичайний колір (E4-T8: темний на стрічці)
            view.Show(59f, true);
            StringAssert.StartsWith("0:59", view.Text);
            StringAssert.Contains("×2", view.Text);
            Assert.AreNotEqual(normal, text.color, "остання хвилина — інший колір тексту");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Show_LastMinute_SwapsRibbonToRedAndBack()
        {
            var go = new GameObject("Timer", typeof(RectTransform));
            TMP_Text text = new GameObject("Label").AddComponent<TextMeshProUGUI>();
            Image ribbon = go.AddComponent<Image>();
            var normal = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            var red = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            TimerView view = go.AddComponent<TimerView>();
            view.Setup(text);
            view.SetupRibbon(ribbon, normal, red, null);
            view.Show(200f, false);
            Assert.AreSame(normal, ribbon.sprite);
            view.Show(59f, true);
            Assert.AreSame(red, ribbon.sprite, "остання хвилина — червона стрічка");
            Assert.Greater(text.color.r + text.color.g + text.color.b, 2.5f, "світлий текст на червоному");
            Object.DestroyImmediate(text.gameObject);
            Object.DestroyImmediate(go);
        }
    }
}
