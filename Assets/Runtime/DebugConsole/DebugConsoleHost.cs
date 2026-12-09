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
    /// keeps it under the DDOL Application host (survives Gameplay/UIRoot unload), and locks gameplay
    /// input while open.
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
            // waits until we reparent onto the host.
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
            instance.transform.SetParent(this.transform, false);
            Destroy(spawnRoot);
            this.consoleRoot = instance.transform;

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
            if (uiRoot == null || uiRoot == this.boundUiRoot)
            {
                return;
            }

            this.boundUiRoot = uiRoot;

            // Intentionally do NOT reparent under UIRoot/System — that ties console lifetime to
            // the Gameplay scene and breaks ~ after death recovery unloads UIRoot.

            if (this.console != null && this.console.IsActive)
            {
                this.boundUiRoot.Controller.SetSystemContentActive(true);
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
