using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using QFSW.QC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    /// <summary>
    /// Spawns Quantum Console under the DDOL application shell for Editor and Development builds.
    /// Locks gameplay input while the console is open without changing time scale.
    /// </summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class DebugConsoleHost : MonoBehaviour
    {
        public const string InputLockReason = "debug-console";

        [SerializeField]
        private GameObject quantumConsolePrefab;

        [SerializeField]
        private GameplayInputGate inputGate;

        private QuantumConsole console;
        private Transform consoleRoot;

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
            this.consoleRoot = instance.transform;
            this.console = instance.GetComponentInChildren<QuantumConsole>(true);
            if (this.console == null)
            {
                Debug.LogError("[DebugConsoleHost] Instantiated prefab has no QuantumConsole component.", this);
                Destroy(instance);
                Destroy(this);
                return;
            }

            this.console.OnActivate += this.OnConsoleActivated;
            this.console.OnDeactivate += this.OnConsoleDeactivated;

            // Prefer closed at boot so gameplay input is not locked until the user opens the console.
            if (this.console.IsActive)
            {
                this.console.Deactivate();
            }

            this.EnsureSingleEventSystem();
            SceneManager.sceneLoaded += this.OnSceneLoaded;
        }

        private void Start()
        {
            this.EnsureSingleEventSystem();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= this.OnSceneLoaded;

            if (this.console != null)
            {
                this.console.OnActivate -= this.OnConsoleActivated;
                this.console.OnDeactivate -= this.OnConsoleDeactivated;
                if (this.console.IsActive)
                {
                    this.ReleaseInputLock();
                }
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            this.EnsureSingleEventSystem();
        }

        private void OnConsoleActivated()
        {
            if (this.inputGate == null)
            {
                return;
            }

            this.inputGate.PushLock(InputLockReason);
        }

        private void OnConsoleDeactivated()
        {
            this.ReleaseInputLock();
        }

        private void ReleaseInputLock()
        {
            if (this.inputGate == null)
            {
                return;
            }

            this.inputGate.PopLock(InputLockReason);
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

            // Keep scene/UIRoot EventSystems; drop duplicates parented under the QC instance.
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
