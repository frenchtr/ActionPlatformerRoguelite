using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class MenuScrollTests
    {
        [Test]
        public void Resolve_WhenSelectionIsInsideAScroller_UsesThatScroller()
        {
            var screen = new GameObject("Screen", typeof(RectTransform), typeof(TestScreen));
            var other = CreateScroll(screen.transform, "Other");
            var inner = CreateScroll(screen.transform, "Inner", typeof(CustomScrollView));
            var row = new GameObject("Row", typeof(RectTransform), typeof(Button));
            row.transform.SetParent(inner.transform, false);

            var resolved = MenuScroll.Resolve(row);

            Assert.AreSame(inner.GetComponent<ScrollRect>(), resolved);
            Assert.AreNotSame(other.GetComponent<ScrollRect>(), resolved);

            Object.DestroyImmediate(screen);
        }

        [Test]
        public void Resolve_WhenSelectionIsASiblingButton_UsesTheScreenScroller()
        {
            var screen = new GameObject("Screen", typeof(RectTransform), typeof(TestScreen));
            var scroll = CreateScroll(screen.transform, "ChoiceScroll");
            var close = new GameObject("Close", typeof(RectTransform), typeof(Button));
            close.transform.SetParent(screen.transform, false);

            var resolved = MenuScroll.Resolve(close);

            Assert.AreSame(scroll.GetComponent<ScrollRect>(), resolved);

            Object.DestroyImmediate(screen);
        }

        [Test]
        public void Resolve_WhenSelectionIsOutsideAScreen_ReturnsNull()
        {
            var hud = new GameObject("Hud", typeof(RectTransform));
            var button = new GameObject("HudButton", typeof(RectTransform), typeof(Button));
            button.transform.SetParent(hud.transform, false);
            var stray = CreateScroll(hud.transform, "Stray");

            Assert.IsNull(MenuScroll.Resolve(button));
            Assert.IsNull(MenuScroll.Resolve(null));
            Assert.IsNotNull(stray.GetComponent<ScrollRect>());

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void Apply_StickUp_MovesContentTowardTheTop()
        {
            var scrollObject = CreateScroll(null, "Scroll");
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content.anchoredPosition = new Vector2(0f, 200f);

            MenuScroll.Apply(scroll, Vector2.up, pixelsPerSecond: 900f, deltaTime: 0.1f);

            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(110f).Within(0.01f));

            Object.DestroyImmediate(scrollObject);
        }

        [Test]
        public void Apply_ZeroOrHorizontalStickOnVerticalRect_DoesNotMoveContent()
        {
            var scrollObject = CreateScroll(null, "Scroll");
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content.anchoredPosition = new Vector2(0f, 200f);
            var before = scroll.content.anchoredPosition;

            MenuScroll.Apply(scroll, Vector2.zero, pixelsPerSecond: 900f, deltaTime: 0.1f);
            MenuScroll.Apply(scroll, Vector2.right, pixelsPerSecond: 900f, deltaTime: 0.1f);

            Assert.AreEqual(before, scroll.content.anchoredPosition);

            Object.DestroyImmediate(scrollObject);
        }

        private static GameObject CreateScroll(Transform parent, string name, System.Type scrollType = null)
        {
            scrollType ??= typeof(ScrollRect);
            var scrollObject = new GameObject(name, typeof(RectTransform), scrollType);
            if (parent != null)
            {
                scrollObject.transform.SetParent(parent, false);
            }

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(scrollObject.transform, false);
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content = contentObject.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Unrestricted;
            scroll.scrollSensitivity = 1f;
            return scrollObject;
        }

        private sealed class TestScreen : UIScreen
        {
        }
    }
}
