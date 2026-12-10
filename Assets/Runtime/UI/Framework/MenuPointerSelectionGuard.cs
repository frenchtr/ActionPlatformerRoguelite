using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// APR-227: a mouse press clears EventSystem selection before the control can take it back.
    /// Remember focus before the input module runs, then put it back while that menu is open.
    /// The repair does not wait for the click action: a press can be consumed before this
    /// component sees it, and the highlight would otherwise stay gone.
    /// A release that closes a menu stays cleared, because that control is no longer active.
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

            var module = this.GetComponent<InputSystemUIInputModule>();
            GameObject hit = null;
            if (ClickHappened(module))
            {
                TryGetClickHit(eventSystem, module, this.raycastResults, out hit);
            }

            MenuPointerSelection.Apply(eventSystem, this.remembered, hit);
        }

        private static bool ClickHappened(InputSystemUIInputModule module)
        {
            var click = module != null && module.leftClick != null ? module.leftClick.action : null;
            if (click != null
                && click.enabled
                && (click.IsPressed() || click.WasPressedThisFrame() || click.WasReleasedThisFrame()))
            {
                return true;
            }

            var pointer = Pointer.current;
            return pointer != null
                && (pointer.press.isPressed
                    || pointer.press.wasPressedThisFrame
                    || pointer.press.wasReleasedThisFrame);
        }

        private static void TryGetClickHit(
            EventSystem eventSystem,
            InputSystemUIInputModule module,
            List<RaycastResult> results,
            out GameObject hit)
        {
            hit = null;
            if (module != null && TryModuleHit(module, out hit))
            {
                return;
            }

            if (module != null && module.point != null && module.point.action != null && module.point.action.enabled)
            {
                if (TryRaycast(eventSystem, module.point.action.ReadValue<Vector2>(), results, out hit))
                {
                    return;
                }
            }

            var pointer = Pointer.current;
            if (pointer != null)
            {
                TryRaycast(eventSystem, pointer.position.ReadValue(), results, out hit);
            }
        }

        private static bool TryModuleHit(InputSystemUIInputModule module, out GameObject hit)
        {
            hit = null;
            var deviceId = -1;
            var control = module.leftClick != null && module.leftClick.action != null
                ? module.leftClick.action.activeControl
                : null;
            if (control != null && control.device != null)
            {
                deviceId = control.device.deviceId;
            }
            else if (Mouse.current != null)
            {
                deviceId = Mouse.current.deviceId;
            }

            if (deviceId < 0)
            {
                return false;
            }

            var result = module.GetLastRaycastResult(deviceId);
            if (!result.isValid)
            {
                return false;
            }

            hit = result.gameObject;
            return hit != null;
        }

        private static bool TryRaycast(
            EventSystem eventSystem,
            Vector2 position,
            List<RaycastResult> results,
            out GameObject hit)
        {
            hit = null;
            var eventData = new PointerEventData(eventSystem)
            {
                position = position,
            };
            results.Clear();
            eventSystem.RaycastAll(eventData, results);
            hit = MenuPointerSelection.ChooseHit(results);
            return hit != null;
        }
    }
}
