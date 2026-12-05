using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Owns the process-lifetime UGUI <see cref="EventSystem"/> on the DDOL Application host.
    /// Guarantees exactly one active <see cref="EventSystem"/> even when additive scenes or
    /// nested UI prefabs bring their own copies.
    /// </summary>
    [DefaultExecutionOrder(-9900)]
    public sealed class UiEventSystemHost : MonoBehaviour
    {
        private const string EventSystemObjectName = "EventSystem";
        private const string UiActionMapName = "UI";

        [SerializeField]
        private InputActionAsset inputActions;

        private EventSystem ownedEventSystem;

        private void Awake()
        {
            this.EnsureOwnedEventSystem();
            this.CullDuplicateEventSystems();
            SceneManager.sceneLoaded += this.OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= this.OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            this.CullDuplicateEventSystems();
        }

        private void EnsureOwnedEventSystem()
        {
            if (this.ownedEventSystem != null)
            {
                this.WireInputModule(this.ownedEventSystem);
                return;
            }

            var existing = this.GetComponentInChildren<EventSystem>(true);
            if (existing != null)
            {
                this.ownedEventSystem = existing;
                this.WireInputModule(existing);
                return;
            }

            var go = new GameObject(EventSystemObjectName);
            go.transform.SetParent(this.transform, false);
            this.ownedEventSystem = go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            this.WireInputModule(this.ownedEventSystem, module);
        }

        private void WireInputModule(EventSystem eventSystem, InputSystemUIInputModule module = null)
        {
            if (eventSystem == null)
            {
                return;
            }

            module ??= eventSystem.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            // Programmatic AddComponent assigns DefaultInputActions in OnEnable; replace with the
            // project InputActionAsset so UI clicks share the same UI map as gameplay.
            if (this.inputActions == null)
            {
                Debug.LogWarning(
                    "[UiEventSystemHost] inputActions is not assigned; falling back to DefaultInputActions.",
                    this);
                module.AssignDefaultActions();
                return;
            }

            var uiMap = this.inputActions.FindActionMap(UiActionMapName, throwIfNotFound: false);
            if (uiMap == null)
            {
                Debug.LogError(
                    $"[UiEventSystemHost] InputActionAsset '{this.inputActions.name}' has no '{UiActionMapName}' map.",
                    this);
                return;
            }

            module.UnassignActions();
            module.actionsAsset = this.inputActions;
            module.point = CreateReference(uiMap, "Point");
            module.move = CreateReference(uiMap, "Navigate");
            module.submit = CreateReference(uiMap, "Submit");
            module.cancel = CreateReference(uiMap, "Cancel");
            module.leftClick = CreateReference(uiMap, "Click");
            module.rightClick = CreateReference(uiMap, "RightClick");
            module.middleClick = CreateReference(uiMap, "MiddleClick");
            module.scrollWheel = CreateReference(uiMap, "ScrollWheel");
            module.trackedDevicePosition = CreateReference(uiMap, "TrackedDevicePosition");
            module.trackedDeviceOrientation = CreateReference(uiMap, "TrackedDeviceOrientation");
        }

        private static InputActionReference CreateReference(InputActionMap map, string actionName)
        {
            var action = map.FindAction(actionName, throwIfNotFound: false);
            return action != null ? InputActionReference.Create(action) : null;
        }

        private void CullDuplicateEventSystems()
        {
            if (this.ownedEventSystem == null)
            {
                this.EnsureOwnedEventSystem();
            }

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (var i = 0; i < systems.Length; i++)
            {
                var candidate = systems[i];
                if (candidate == null || candidate == this.ownedEventSystem)
                {
                    continue;
                }

                // Disable + DestroyImmediate so EventSystem.Update never sees two active systems
                // in the same frame (Destroy alone defers until end-of-frame).
                candidate.enabled = false;
                Object.DestroyImmediate(candidate.gameObject);
            }
        }
    }
}
