using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Minimal controller focus for APR-77. Selects the first usable Selectable under a screen.
    /// Restore-on-close remains APR-78.
    /// </summary>
    public static class UIScreenFocus
    {
        public static void SelectFirst(Component root)
        {
            if (root == null)
            {
                return;
            }

            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            if (eventSystem == null)
            {
                return;
            }

            var selectables = root.GetComponentsInChildren<Selectable>(includeInactive: false);
            for (var i = 0; i < selectables.Length; i++)
            {
                var selectable = selectables[i];
                if (selectable == null
                    || selectable is Scrollbar
                    || !selectable.IsInteractable()
                    || !selectable.gameObject.activeInHierarchy)
                {
                    continue;
                }

                eventSystem.SetSelectedGameObject(selectable.gameObject);
                return;
            }
        }

        public static void Clear()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            if (eventSystem == null)
            {
                return;
            }

            eventSystem.SetSelectedGameObject(null);
        }

        /// <summary>
        /// If the current selection is missing or no longer interactable, select the first usable control.
        /// </summary>
        public static void EnsureValid(Component root)
        {
            if (root == null)
            {
                return;
            }

            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            if (eventSystem == null)
            {
                return;
            }

            var selected = eventSystem.currentSelectedGameObject;
            if (selected != null)
            {
                var selectable = selected.GetComponent<Selectable>();
                if (selectable != null
                    && selectable.IsInteractable()
                    && selectable.gameObject.activeInHierarchy
                    && selected.transform.IsChildOf(root.transform))
                {
                    return;
                }
            }

            SelectFirst(root);
        }
    }
}
