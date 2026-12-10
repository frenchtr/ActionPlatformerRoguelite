using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Repairs controller focus after a mouse press.
    /// The input module clears the current selection before <see cref="Selectable.OnPointerDown"/>,
    /// and that method only selects an interactable control whose navigation is not None.
    /// A press on a sold card, an owned upgrade, or a scrollbar therefore drops focus.
    /// </summary>
    public static class MenuPointerSelection
    {
        public static void Apply(EventSystem eventSystem, GameObject remembered, GameObject pointerHit)
        {
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null)
            {
                return;
            }

            var selectable = pointerHit != null
                ? pointerHit.GetComponentInParent<Selectable>()
                : null;
            if (TakesFocus(selectable))
            {
                eventSystem.SetSelectedGameObject(selectable.gameObject);
                return;
            }

            // A press that did not land on a menu control keeps the background-click deselect.
            if (selectable == null || remembered == null)
            {
                return;
            }

            if (IsRestorable(remembered))
            {
                eventSystem.SetSelectedGameObject(remembered);
                return;
            }

            UIScreenFocus.EnsureValid(selectable.GetComponentInParent<UIScreen>());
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
