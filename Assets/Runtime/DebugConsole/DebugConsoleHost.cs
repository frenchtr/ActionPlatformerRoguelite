using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using QFSW.QC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    /// <summary>
    /// Spawns Quantum Console for Editor/dev builds, toggles it from the Input System Debug map (~),
    /// parents it under <see cref="UIRoot"/> System when available, and locks gameplay input while open.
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

            var instance = Instantiate(this.quantumConsolePrefab, this.transform);
            instance.name = this.quantumConsolePrefab.name;
            instance.transform.localScale = Vector3.one;
            this.consoleRoot = instance.transform;
            this.console = instance.GetComponentInChildren<QuantumConsole>(true);
            if (this.console == null)
            {
                Debug.LogError("[DebugConsoleHost] Instantiated prefab has no QuantumConsole component.", this);
                Destroy(instance);
                Destroy(this);
                return;
            }

            if (this.keyConfig != null)
            {
                this.console.KeyConfig = this.keyConfig;
            }

            this.ConfigureConsoleCanvas();
            this.console.OnActivate += this.OnConsoleActivated;
            this.console.OnDeactivate += this.OnConsoleDeactivated;

            if (this.console.IsActive)
            {
                this.console.Deactivate();
            }

            this.BindToggleAction();
            this.TryBindUiRoot();
            this.EnsureSingleEventSystem();
            SceneManager.sceneLoaded += this.OnSceneLoaded;
        }

        private void Start()
        {
            this.TryBindUiRoot();
            this.EnsureSingleEventSystem();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= this.OnSceneLoaded;
            this.UnbindToggleAction();

            if (this.console != null)
            {
                this.console.OnActivate -= this.OnConsoleActivated;
                this.console.OnDeactivate -= this.OnConsoleDeactivated;
                if (this.console.IsActive)
                {
                    this.OnConsoleDeactivated();
                }
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            this.TryBindUiRoot();
            this.EnsureSingleEventSystem();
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
            if (this.console == null || !context.performed)
            {
                return;
            }

            this.console.Toggle();
        }

        private void TryBindUiRoot()
        {
            if (this.consoleRoot == null)
            {
                return;
            }

            var uiRoot = Object.FindAnyObjectByType<UIRoot>();
            if (uiRoot == null || uiRoot == this.boundUiRoot)
            {
                return;
            }

            this.boundUiRoot = uiRoot;

            UILayer systemLayer = null;
            foreach (var layer in uiRoot.GetComponentsInChildren<UILayer>(true))
            {
                if (layer.LayerId == UILayerId.System)
                {
                    systemLayer = layer;
                    break;
                }
            }

            if (systemLayer == null)
            {
                Debug.LogWarning("[DebugConsoleHost] UIRoot System layer not found; console stays on Application.", this);
                return;
            }

            this.consoleRoot.SetParent(systemLayer.RectTransform, false);
            this.consoleRoot.SetAsLastSibling();
            var rect = this.consoleRoot as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                // Do not force localScale — Quantum Console owns show/hide via container SetActive.
                rect.localScale = Vector3.one;
            }

            this.ConfigureConsoleCanvas();

            if (this.console != null && this.console.IsActive)
            {
                uiRoot.Controller.SetSystemContentActive(true);
                this.systemLayerOwned = true;
            }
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

            canvas.overrideSorting = true;
            canvas.sortingOrder = 5000;
            if (this.consoleRoot.GetComponent<GraphicRaycaster>() == null)
            {
                this.consoleRoot.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void OnConsoleActivated()
        {
            this.inputGate?.PushLock(InputLockReason);

            if (this.boundUiRoot?.Controller != null)
            {
                this.boundUiRoot.Controller.SetSystemContentActive(true);
                this.systemLayerOwned = true;
            }
        }

        private void OnConsoleDeactivated()
        {
            this.ReleaseInputLock();

            if (this.systemLayerOwned && this.boundUiRoot?.Controller != null)
            {
                this.boundUiRoot.Controller.SetSystemContentActive(false);
                this.systemLayerOwned = false;
            }
        }

        private void ReleaseInputLock()
        {
            this.inputGate?.PopLock(InputLockReason);
        }

        private void EnsureSingleEventSystem()
        {
            var systems = Object.FindObjectsByType<EventSystem>();
            if (systems.Length == 0)
            {
                var go = new GameObject("EventSystem");
                go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (systems.Length == 1 || this.consoleRoot == null)
            {
                return;
            }

            foreach (var system in systems)
            {
                if (system == null)
                {
                    continue;
                }

                var systemTransform = system.transform;
                if (systemTransform == this.consoleRoot || systemTransform.IsChildOf(this.consoleRoot))
                {
                    Destroy(system.gameObject);
                }
            }
        }
    }
}
