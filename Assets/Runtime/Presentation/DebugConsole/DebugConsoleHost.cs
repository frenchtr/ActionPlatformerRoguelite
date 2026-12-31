using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using QFSW.QC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Spawns Quantum Console for Editor/dev builds, toggles it from the Input System Debug map (~),
    /// parents it under the UIRoot System layer, and locks gameplay input while open.
    /// The host itself stays on the Application object. The console does not: a canvas left on
    /// DontDestroyOnLoad draws above the UI stack and keeps receiving clicks after the panel closes.
    /// When a run reset unloads UIRoot, the next scene load spawns the console onto the new stack.
    /// </summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class DebugConsoleHost : MonoBehaviour
    {
        public const string InputLockReason = "debug-console";
        public const string ToggleActionMap = "Debug";
        public const string ToggleActionName = "ToggleConsole";

        [SerializeField]
        private GameObject quantumConsolePrefab;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private InputActionAsset inputActions;

        [SerializeField]
        private QuantumKeyConfig keyConfig;

        private QuantumConsole console;
        private Transform consoleRoot;
        private InputAction toggleAction;
        private UIRoot boundUiRoot;
        private bool systemLayerOwned;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                Destroy(this);
                return;
            }

            if (this.quantumConsolePrefab == null)
            {
                Debug.LogWarning("[DebugConsoleHost] Quantum Console prefab is not assigned.", this);
                Destroy(this);
                return;
            }

            if (!this.EnsureConsoleInstance())
            {
                Destroy(this);
                return;
            }

            this.BindToggleAction();
            this.TryResolveUiRoot();
            SceneManager.sceneLoaded += this.OnSceneLoaded;
        }

        private void Start()
        {
            this.TryResolveUiRoot();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= this.OnSceneLoaded;
            this.UnbindToggleAction();
            this.UnwireConsole();
            this.ReleaseInputLock();
            this.ClearSystemLayerOwnership();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            this.EnsureConsoleInstance();
            this.TryResolveUiRoot();
        }

        private bool EnsureConsoleInstance()
        {
            if (this.console != null && this.consoleRoot != null)
            {
                return true;
            }

            // Stale Unity fake-nulls after a prior instance was destroyed with UIRoot.
            this.console = null;
            this.consoleRoot = null;
            this.ReleaseInputLock();
            this.ClearSystemLayerOwnership();

            if (this.quantumConsolePrefab == null)
            {
                return false;
            }

            // Parent is inactive, so the prefab's OnEnable (and its activate-on-startup scan)
            // waits until the console is parented under the System layer.
            var spawnRoot = new GameObject("DebugConsoleSpawn");
            spawnRoot.SetActive(false);
            spawnRoot.transform.SetParent(this.transform, false);

            var instance = Instantiate(this.quantumConsolePrefab, spawnRoot.transform);
            instance.name = this.quantumConsolePrefab.name;
            instance.transform.localScale = Vector3.one;
            this.console = instance.GetComponentInChildren<QuantumConsole>(true);
            if (this.console == null)
            {
                Debug.LogError("[DebugConsoleHost] Instantiated prefab has no QuantumConsole component.", this);
                Destroy(instance);
                Destroy(spawnRoot);
                this.consoleRoot = null;
                return false;
            }

            DebugConsoleStartup.Apply(this.console);
            this.consoleRoot = instance.transform;
            this.NestDimmerInContainer();

            if (this.keyConfig != null)
            {
                this.console.KeyConfig = this.keyConfig;
            }

            this.console.OnActivate += this.OnConsoleActivated;
            this.console.OnDeactivate += this.OnConsoleDeactivated;

            // Stay inactive on the host until a UIRoot exists. Enabling the canvas here would
            // leave it on DontDestroyOnLoad, above every menu.
            spawnRoot.transform.SetParent(this.transform, false);
            this.TryResolveUiRoot();
            if (this.console.IsActive)
            {
                this.console.Deactivate();
            }

            this.ConfigureConsoleCanvas();
            return true;
        }

        private void UnwireConsole()
        {
            if (this.console != null)
            {
                this.console.OnActivate -= this.OnConsoleActivated;
                this.console.OnDeactivate -= this.OnConsoleDeactivated;
                if (this.console.IsActive)
                {
                    this.OnConsoleDeactivated();
                }
            }

            this.console = null;
            this.consoleRoot = null;
        }

        private void BindToggleAction()
        {
            if (this.inputActions == null)
            {
                Debug.LogWarning("[DebugConsoleHost] InputActionAsset is not assigned; ~ toggle will not work.", this);
                return;
            }

            var map = this.inputActions.FindActionMap(ToggleActionMap, throwIfNotFound: false);
            this.toggleAction = map?.FindAction(ToggleActionName, throwIfNotFound: false);
            if (this.toggleAction == null)
            {
                Debug.LogWarning(
                    $"[DebugConsoleHost] Missing '{ToggleActionMap}/{ToggleActionName}' on {this.inputActions.name}.",
                    this);
                return;
            }

            map.Enable();
            this.toggleAction.performed += this.OnTogglePerformed;
        }

        private void UnbindToggleAction()
        {
            if (this.toggleAction == null)
            {
                return;
            }

            this.toggleAction.performed -= this.OnTogglePerformed;
            this.toggleAction = null;
        }

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (!this.EnsureConsoleInstance())
            {
                return;
            }

            this.TryResolveUiRoot();
            this.console.Toggle();
        }

        private void TryResolveUiRoot()
        {
            if (this.boundUiRoot == null)
            {
                this.boundUiRoot = null;
                this.systemLayerOwned = false;
            }

            var uiRoot = Object.FindAnyObjectByType<UIRoot>();
            if (uiRoot == null)
            {
                return;
            }

            if (uiRoot != this.boundUiRoot)
            {
                this.boundUiRoot = uiRoot;
                this.systemLayerOwned = false;
                if (this.console != null && this.console.IsActive && uiRoot.Controller != null)
                {
                    uiRoot.Controller.SetSystemContentActive(true);
                    this.systemLayerOwned = true;
                }
            }

            this.PlaceInUiStack();
        }

        /// <summary>
        /// Tests and scene reloads use this to attach an already spawned console to a known root.
        /// </summary>
        internal void AdoptConsole(QuantumConsole spawned, UIRoot uiRoot)
        {
            this.console = spawned;
            this.consoleRoot = spawned != null ? spawned.transform : null;
            this.NestDimmerInContainer();
            this.PlaceInUiStack(uiRoot);
        }

        /// <summary>
        /// Parents the spawned console under <paramref name="uiRoot"/>'s System layer.
        /// </summary>
        internal void PlaceInUiStack(UIRoot uiRoot)
        {
            this.boundUiRoot = uiRoot;
            this.PlaceInUiStack();
        }

        private void PlaceInUiStack()
        {
            if (this.boundUiRoot == null || this.consoleRoot == null)
            {
                return;
            }

            this.NestDimmerInContainer();
            var parked = this.consoleRoot.parent;
            this.boundUiRoot.AttachSystemContent((RectTransform)this.consoleRoot);
            if (parked != null && parked.name == "DebugConsoleSpawn")
            {
                DestroyObject(parked.gameObject);
            }

            this.ConfigureConsoleCanvas();
        }

        /// <summary>
        /// The dimmer is a stretched raycast image. Its prefab parent is missing, so Unity leaves
        /// it on the canvas. It has to live under the panel Quantum Console deactivates, or a
        /// closed console keeps swallowing every other UI click.
        /// </summary>
        private void NestDimmerInContainer()
        {
            if (this.consoleRoot == null)
            {
                return;
            }

            var container = FindNamed(this.consoleRoot, "ConsoleRect");
            var dimmer = FindNamed(this.consoleRoot, "Dim");
            if (container == null || dimmer == null || dimmer.IsChildOf(container))
            {
                return;
            }

            dimmer.SetParent(container, false);
            dimmer.SetAsFirstSibling();
            if (dimmer is RectTransform rect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;
            }
        }

        private static Canvas FindParentCanvas(Transform node)
        {
            var current = node != null ? node.parent : null;
            while (current != null)
            {
                var canvas = current.GetComponent<Canvas>();
                if (canvas != null)
                {
                    return canvas;
                }

                current = current.parent;
            }

            return null;
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void ConfigureConsoleCanvas()
        {
            if (this.consoleRoot == null)
            {
                return;
            }

            var canvas = this.consoleRoot.GetComponent<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var parentCanvas = FindParentCanvas(this.consoleRoot);
            // Unity drops overrideSorting writes while the canvas is inactive, because it
            // still counts as a root canvas. The sort has to be applied once it is live
            // under the System layer, then the previous active state is restored.
            var canvasObject = canvas.gameObject;
            var wasActive = canvasObject.activeSelf;
            if (!canvas.isActiveAndEnabled && parentCanvas != null && parentCanvas.isActiveAndEnabled)
            {
                canvasObject.SetActive(true);
            }

            canvas.overrideSorting = parentCanvas != null;
            if (parentCanvas != null)
            {
                canvas.sortingOrder = parentCanvas.sortingOrder;
            }

            if (canvasObject.activeSelf != wasActive)
            {
                canvasObject.SetActive(wasActive);
            }

            var raycaster = this.consoleRoot.GetComponent<GraphicRaycaster>();
            if (raycaster == null)
            {
                raycaster = this.consoleRoot.gameObject.AddComponent<GraphicRaycaster>();
            }

            raycaster.enabled = this.console != null && this.console.IsActive;
        }

        private void SetConsoleRaycasterEnabled(bool enabled)
        {
            if (this.consoleRoot == null)
            {
                return;
            }

            var raycaster = this.consoleRoot.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                raycaster.enabled = enabled;
            }
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private void OnConsoleActivated()
        {
            this.SetConsoleRaycasterEnabled(true);
            this.inputGate?.PushLock(InputLockReason);

            if (this.boundUiRoot == null)
            {
                this.boundUiRoot = null;
                this.systemLayerOwned = false;
                this.TryResolveUiRoot();
            }

            if (this.boundUiRoot?.Controller != null)
            {
                this.boundUiRoot.Controller.SetSystemContentActive(true);
                this.systemLayerOwned = true;
            }
        }

        private void OnConsoleDeactivated()
        {
            this.SetConsoleRaycasterEnabled(false);
            this.ReleaseInputLock();
            this.ClearSystemLayerOwnership();
        }

        private void ReleaseInputLock()
        {
            this.inputGate?.PopLock(InputLockReason);
        }

        private void ClearSystemLayerOwnership()
        {
            if (!this.systemLayerOwned)
            {
                return;
            }

            if (this.boundUiRoot?.Controller != null)
            {
                this.boundUiRoot.Controller.SetSystemContentActive(false);
            }

            this.systemLayerOwned = false;
        }
        
    }
}
