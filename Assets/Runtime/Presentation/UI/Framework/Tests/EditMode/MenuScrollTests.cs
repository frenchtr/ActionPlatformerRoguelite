using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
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

        [Test]
        public void BringSelectionIntoView_ScrollsARowBelowTheFoldIntoTheViewport()
        {
            var (scroll, item) = BuildList(itemOffsetFromTop: 360f);

            Assert.IsFalse(Contains(scroll.viewport, item));

            Assert.IsTrue(MenuScroll.BringSelectionIntoView(item.gameObject));

            Assert.IsTrue(Contains(scroll.viewport, item));
            Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(0f));

            Object.DestroyImmediate(scroll.gameObject);
        }

        [Test]
        public void BringSelectionIntoView_ScrollsARowAboveTheFoldBackIntoTheViewport()
        {
            var (scroll, item) = BuildList(itemOffsetFromTop: 0f);
            scroll.content.anchoredPosition = new Vector2(0f, 300f);
            Assert.IsFalse(Contains(scroll.viewport, item));

            Assert.IsTrue(MenuScroll.BringSelectionIntoView(item.gameObject));

            Assert.IsTrue(Contains(scroll.viewport, item));
            Assert.That(scroll.content.anchoredPosition.y, Is.LessThan(300f));

            Object.DestroyImmediate(scroll.gameObject);
        }

        [Test]
        public void BringSelectionIntoView_LeavesAVisibleRowAndAnOutsideButtonAlone()
        {
            var (scroll, item) = BuildList(itemOffsetFromTop: 16f);
            var outside = new GameObject("Close", typeof(RectTransform), typeof(Button));
            outside.transform.SetParent(scroll.transform, false);

            Assert.IsFalse(MenuScroll.BringSelectionIntoView(item.gameObject));
            Assert.AreEqual(Vector2.zero, scroll.content.anchoredPosition);
            Assert.IsFalse(MenuScroll.BringSelectionIntoView(outside));

            Object.DestroyImmediate(scroll.gameObject);
        }

        [Test]
        public void FollowSelection_ScrollsOnChange_AndDoesNotFightALaterStickScroll()
        {
            var (scroll, item) = BuildList(itemOffsetFromTop: 360f);
            GameObject previous = null;

            Assert.IsTrue(MenuScroll.FollowSelection(ref previous, item.gameObject));
            Assert.IsTrue(Contains(scroll.viewport, item));

            scroll.content.anchoredPosition = Vector2.zero;
            Assert.IsFalse(MenuScroll.FollowSelection(ref previous, item.gameObject));
            Assert.AreEqual(Vector2.zero, scroll.content.anchoredPosition);

            Object.DestroyImmediate(scroll.gameObject);
        }

        private static (ScrollRect scroll, RectTransform item) BuildList(float itemOffsetFromTop)
        {
            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            var scrollRect = scrollObject.GetComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRect.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRect.sizeDelta = new Vector2(200f, 100f);

            var viewportObject = new GameObject("Viewport", typeof(RectTransform));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            var viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            var content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 400f);
            content.anchoredPosition = Vector2.zero;

            var itemObject = new GameObject("Item", typeof(RectTransform), typeof(Button));
            itemObject.transform.SetParent(contentObject.transform, false);
            var item = itemObject.GetComponent<RectTransform>();
            item.anchorMin = new Vector2(0f, 1f);
            item.anchorMax = new Vector2(1f, 1f);
            item.pivot = new Vector2(0.5f, 1f);
            item.sizeDelta = new Vector2(0f, 40f);
            item.anchoredPosition = new Vector2(0f, -itemOffsetFromTop);

            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Unrestricted;
            return (scroll, item);
        }

        private static bool Contains(RectTransform viewport, RectTransform item)
        {
            var view = WorldBounds(viewport);
            var target = WorldBounds(item);
            const float slop = 0.5f;
            return target.min.x >= view.min.x - slop
                && target.max.x <= view.max.x + slop
                && target.min.y >= view.min.y - slop
                && target.max.y <= view.max.y + slop;
        }

        private static Bounds WorldBounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var bounds = new Bounds(corners[0], Vector3.zero);
            for (var i = 1; i < 4; i++)
            {
                bounds.Encapsulate(corners[i]);
            }

            return bounds;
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
