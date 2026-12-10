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
    /// A press on a sold card, a scrollbar, the gap inside a dialog, or a chip
    /// that does not raycast therefore drops the highlight.
    /// </summary>
    public static class MenuPointerSelection
    {
        public static void Apply(EventSystem eventSystem, GameObject remembered, GameObject pointerHit)
        {
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null)
            {
                return;
            }

            if (pointerHit == null)
            {
                KeepOpenMenuFocus(eventSystem, remembered, ScreenOf(remembered));
                return;
            }

            var selectable = pointerHit.GetComponentInParent<Selectable>();
            if (TakesFocus(selectable))
            {
                eventSystem.SetSelectedGameObject(selectable.gameObject);
                return;
            }

            if (IsDismissSurface(pointerHit))
            {
                return;
            }

            KeepOpenMenuFocus(eventSystem, remembered, pointerHit.GetComponentInParent<UIScreen>());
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

        /// <summary>
        /// Hub and shop dialogs use a full-screen child named Dimmer as the outside-the-window click catcher.
        /// </summary>
        private static bool IsDismissSurface(GameObject hit)
        {
            var current = hit.transform;
            while (current != null)
            {
                if (current.name == "Dimmer")
                {
                    return true;
                }

                if (current.GetComponent<UIScreen>() != null)
                {
                    return false;
                }

                current = current.parent;
            }

            return false;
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
