using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Routes a stick reading to the scroll view the player is looking at.
    /// A scroller that contains the selection wins. Otherwise the open screen's scroller
    /// is used, so a focused button outside the list (run summary Close) still scrolls it.
    /// </summary>
    public static class MenuScroll
    {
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
    }
}
