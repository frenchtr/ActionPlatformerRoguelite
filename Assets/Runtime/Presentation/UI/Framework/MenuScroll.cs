using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Routes a stick reading to the scroll view the player is looking at.
    /// A scroller that contains the selection wins. Otherwise the open screen's scroller
    /// is used, so a focused button outside the list (run summary Close) still scrolls it.
    /// </summary>
    public static class MenuScroll
    {
        /// <summary>
        /// Keeps a focus outline inside the mask instead of flush with the clip edge.
        /// </summary>
        public const float ViewPadding = 8f;

        public static ScrollRect Resolve(GameObject selected)
        {
            if (selected == null)
            {
                return null;
            }

            var ancestor = selected.GetComponentInParent<ScrollRect>();
            if (ancestor != null && ancestor.isActiveAndEnabled)
            {
                return ancestor;
            }

            var screen = selected.GetComponentInParent<UIScreen>();
            if (screen == null)
            {
                return null;
            }

            var rects = screen.GetComponentsInChildren<ScrollRect>(includeInactive: false);
            for (var i = 0; i < rects.Length; i++)
            {
                var rect = rects[i];
                if (rect != null && rect.isActiveAndEnabled && (rect.horizontal || rect.vertical))
                {
                    return rect;
                }
            }

            return null;
        }

        /// <summary>
        /// Stick up matches mouse-wheel up: content moves toward the start of the list.
        /// Only axes the rect scrolls are applied, so a sideways stick does not move a vertical list.
        /// </summary>
        public static void Apply(ScrollRect scrollRect, Vector2 stick, float pixelsPerSecond, float deltaTime)
        {
            if (scrollRect == null || pixelsPerSecond == 0f || deltaTime == 0f)
            {
                return;
            }

            var scrollDelta = new Vector2(
                scrollRect.horizontal ? stick.x : 0f,
                scrollRect.vertical ? stick.y : 0f);
            if (scrollDelta.sqrMagnitude <= 0f)
            {
                return;
            }

            scrollDelta *= pixelsPerSecond * deltaTime;
            var eventData = new PointerEventData(EventSystem.current)
            {
                scrollDelta = scrollDelta,
            };
            scrollRect.OnScroll(eventData);
        }

        /// <summary>
        /// Scrolls when <paramref name="selected"/> changes to a row inside a list.
        /// The same selection does not scroll again, so a right-stick scroll can move that row off screen.
        /// </summary>
        public static bool FollowSelection(ref GameObject previous, GameObject selected)
        {
            if (selected == previous)
            {
                return false;
            }

            previous = selected;
            return BringSelectionIntoView(selected);
        }

        /// <summary>
        /// Moves the scroller that contains <paramref name="selected"/> until that rect sits inside the viewport.
        /// A focused control outside the list, such as run summary Close, is left alone.
        /// </summary>
        public static bool BringSelectionIntoView(GameObject selected)
        {
            if (selected == null)
            {
                return false;
            }

            var scrollRect = selected.GetComponentInParent<ScrollRect>();
            if (scrollRect == null
                || !scrollRect.isActiveAndEnabled
                || scrollRect.content == null
                || !selected.transform.IsChildOf(scrollRect.content))
            {
                return false;
            }

            var target = selected.transform as RectTransform;
            if (target == null)
            {
                return false;
            }

            return BringIntoView(scrollRect, target);
        }

        public static bool BringIntoView(ScrollRect scrollRect, RectTransform target)
        {
            if (scrollRect == null || target == null || scrollRect.content == null)
            {
                return false;
            }

            Canvas.ForceUpdateCanvases();

            var viewport = scrollRect.viewport != null
                ? scrollRect.viewport
                : scrollRect.transform as RectTransform;
            if (viewport == null)
            {
                return false;
            }

            var content = scrollRect.content;
            var targetBounds = RectBoundsInLocalSpace(content, target);
            var viewBounds = RectBoundsInLocalSpace(content, viewport);
            Inset(ref viewBounds, scrollRect.horizontal, scrollRect.vertical);

            var delta = Vector2.zero;
            if (scrollRect.vertical)
            {
                if (targetBounds.max.y > viewBounds.max.y)
                {
                    delta.y = viewBounds.max.y - targetBounds.max.y;
                }
                else if (targetBounds.min.y < viewBounds.min.y)
                {
                    delta.y = viewBounds.min.y - targetBounds.min.y;
                }
            }

            if (scrollRect.horizontal)
            {
                if (targetBounds.min.x < viewBounds.min.x)
                {
                    delta.x = viewBounds.min.x - targetBounds.min.x;
                }
                else if (targetBounds.max.x > viewBounds.max.x)
                {
                    delta.x = viewBounds.max.x - targetBounds.max.x;
                }
            }

            if (delta.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            content.anchoredPosition += delta;
            return true;
        }

        private static Bounds RectBoundsInLocalSpace(Transform space, RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var toLocal = space.worldToLocalMatrix;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (var i = 0; i < 4; i++)
            {
                var local = toLocal.MultiplyPoint3x4(corners[i]);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }

            var bounds = new Bounds(min, Vector3.zero);
            bounds.Encapsulate(max);
            return bounds;
        }

        private static void Inset(ref Bounds bounds, bool horizontal, bool vertical)
        {
            var padX = horizontal ? Mathf.Min(ViewPadding, bounds.size.x * 0.25f) : 0f;
            var padY = vertical ? Mathf.Min(ViewPadding, bounds.size.y * 0.25f) : 0f;
            bounds.min += new Vector3(padX, padY, 0f);
            bounds.max -= new Vector3(padX, padY, 0f);
        }
    }
}
