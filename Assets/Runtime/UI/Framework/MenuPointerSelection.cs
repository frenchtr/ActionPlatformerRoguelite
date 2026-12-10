using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Repairs controller focus after a mouse press.
    /// The input module clears the current selection on pointer down, and
    /// <see cref="Selectable.OnPointerDown"/> only puts it back when the raycast
    /// hits an interactable control whose navigation is not None.
    /// While a menu is open, a press that does not land on one of its controls
    /// keeps the highlight, including the dimmer, dialog padding, and HUD graphics
    /// that sit in front of the menu canvas.
    /// </summary>
    public static class MenuPointerSelection
    {
        public static void Apply(EventSystem eventSystem, GameObject remembered, GameObject pointerHit)
        {
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null)
            {
                return;
            }

            var selectable = pointerHit != null ? pointerHit.GetComponentInParent<Selectable>() : null;
            if (TakesFocus(selectable) && BelongsToOpenMenu(selectable.gameObject, remembered))
            {
                eventSystem.SetSelectedGameObject(selectable.gameObject);
                return;
            }

            var screen = pointerHit != null ? pointerHit.GetComponentInParent<UIScreen>() : null;
            if (screen == null || !screen.isActiveAndEnabled)
            {
                screen = ScreenOf(remembered);
            }

            KeepOpenMenuFocus(eventSystem, remembered, screen);
        }

        /// <summary>
        /// Prefers a menu control behind a HUD graphic. The HUD canvas is screen-space
        /// overlay, so its raycasts sort in front of the world-space menu canvases.
        /// </summary>
        public static GameObject ChooseHit(IReadOnlyList<RaycastResult> results)
        {
            if (results == null || results.Count == 0)
            {
                return null;
            }

            GameObject front = null;
            for (var i = 0; i < results.Count; i++)
            {
                var candidate = results[i].gameObject;
                if (candidate == null)
                {
                    continue;
                }

                if (front == null)
                {
                    front = candidate;
                }

                var selectable = candidate.GetComponentInParent<Selectable>();
                if (TakesFocus(selectable) && selectable.GetComponentInParent<UIScreen>() != null)
                {
                    return candidate;
                }
            }

            return front;
        }

        private static void KeepOpenMenuFocus(EventSystem eventSystem, GameObject remembered, UIScreen screen)
        {
            if (screen == null || !screen.isActiveAndEnabled)
            {
                return;
            }

            if (IsRestorable(remembered) && remembered.transform.IsChildOf(screen.transform))
            {
                eventSystem.SetSelectedGameObject(remembered);
                return;
            }

            UIScreenFocus.EnsureValid(screen);
        }

        private static UIScreen ScreenOf(GameObject remembered)
        {
            return remembered != null ? remembered.GetComponentInParent<UIScreen>() : null;
        }

        private static bool BelongsToOpenMenu(GameObject selectable, GameObject remembered)
        {
            var screen = selectable.GetComponentInParent<UIScreen>();
            if (screen != null && screen.isActiveAndEnabled)
            {
                return true;
            }

            var menu = ScreenOf(remembered);
            return menu == null || !menu.isActiveAndEnabled;
        }

        private static bool TakesFocus(Selectable selectable)
        {
            return selectable != null
                && !(selectable is Scrollbar)
                && selectable.isActiveAndEnabled
                && selectable.IsInteractable();
        }

        private static bool IsRestorable(GameObject remembered)
        {
            if (remembered == null || !remembered.activeInHierarchy)
            {
                return false;
            }

            var selectable = remembered.GetComponent<Selectable>();
            return selectable != null
                && selectable.isActiveAndEnabled
                && selectable.IsInteractable();
        }
    }
}
