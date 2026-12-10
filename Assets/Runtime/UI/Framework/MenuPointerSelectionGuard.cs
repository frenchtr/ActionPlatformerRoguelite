using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// APR-227: a mouse press on some menu controls clears EventSystem selection.
    /// Remember focus before the input module runs, then repair it after the press.
    /// A release that closes a menu is left cleared, because the pointer is no longer held.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class MenuPointerSelectionGuard : MonoBehaviour
    {
        private readonly List<RaycastResult> raycastResults = new();

        private GameObject remembered;

        private void Update()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            var selected = eventSystem.currentSelectedGameObject;
            if (selected != null)
            {
                this.remembered = selected;
            }
        }

        private void LateUpdate()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject != null)
            {
                return;
            }

            if (!TryGetPressedHit(eventSystem, this.raycastResults, out var hit))
            {
                return;
            }

            MenuPointerSelection.Apply(eventSystem, this.remembered, hit);
        }

        private static bool TryGetPressedHit(
            EventSystem eventSystem,
            List<RaycastResult> results,
            out GameObject hit)
        {
            hit = null;
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                return false;
            }

            var eventData = new PointerEventData(eventSystem)
            {
                position = pointer.position.ReadValue(),
            };
            results.Clear();
            eventSystem.RaycastAll(eventData, results);
            if (results.Count == 0)
            {
                return false;
            }

            hit = results[0].gameObject;
            return hit != null;
        }
    }
}
