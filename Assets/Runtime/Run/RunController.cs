using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// MonoBehaviour adapter for run lifecycle. Holds serialized wiring and forwards to
    /// <see cref="RunDriver"/>. Process entry lives on the persistent Gameplay scene.
    /// </summary>
    public sealed class RunController : MonoBehaviour, IRunLifecycle
    {
        [Header("Chain")]
        [SerializeField]
        private EncounterChainDefinition encounterChainDefinition;

        [SerializeField]
        private int keepBehind = 1;

        [SerializeField]
        [Min(0)]
        [Tooltip("Chain modules to keep loaded ahead of the current index. On Play, also preloads this many from the start Hub before Begin Run.")]
        private int preloadAhead = 2;

        [SerializeField]
        [Tooltip("When the start Hub is present, also load a Cap snapped onto the Hub's west (previous) coupler.")]
        private bool preloadHubWestGate = true;

        [SerializeField]
        [Tooltip("When the trailing Hub is loaded after the boss walkout, also load a Cap snapped onto the Hub's east (next) coupler.")]
        private bool preloadTrailingHubEastGate = true;

        [SerializeField]
        [Tooltip("Scene used for west/east Caps (typically Gate).")]
        private string hubWestGateSceneName = "Gate";

        [Header("Run")]
        [SerializeField]
        private bool beginOnStart;

        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition defaultStarterKit;

        [Header("Participants")]
        [SerializeField]
        private Transform playerRoot;

        [Header("Dependencies")]
        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ApplicationService applicationService;

        private RunDriver driver;

        public bool RunActive => this.driver != null && this.driver.RunActive;

        public int CurrentChainIndex => this.driver != null ? this.driver.CurrentChainIndex : 0;

        public ModuleStreamer Streamer => this.driver?.Streamer;

        /// <summary>Alias for agent scripts / older call sites.</summary>
        public ModuleStreamer RoomLoader => this.Streamer;

        private void Awake()
        {
            this.EnsureDriver();
            this.BindLifecycleToApplication();
        }

        private void OnEnable()
        {
            this.EnsureDriver().OnEnable();
            this.BindLifecycleToApplication();
        }

        private void OnDisable()
        {
            this.driver?.OnDisable();
        }

        private void OnDestroy()
        {
            this.UnbindLifecycleFromApplication();
        }

        private async void Start()
        {
            await this.EnsureDriver().StartAsync();
        }

        public Task BeginRunAsync(StarterKitDefinition starterKit)
        {
            return this.EnsureDriver().BeginRunAsync(starterKit);
        }

        public Task RecoverFromDeathAsync()
        {
            return this.EnsureDriver().RecoverFromDeathAsync();
        }

        private RunDriver EnsureDriver()
        {
            if (this.driver != null)
            {
                this.PushConfigToDriver();
                return this.driver;
            }

            this.driver = new RunDriver(this.ResolveDependencies);
            this.PushConfigToDriver();
            return this.driver;
        }

        private void PushConfigToDriver()
        {
            this.driver.Configure(
                this.encounterChainDefinition,
                this.keepBehind,
                this.preloadAhead,
                this.preloadHubWestGate,
                this.preloadTrailingHubEastGate,
                this.hubWestGateSceneName,
                this.beginOnStart,
                this.runSession,
                this.defaultStarterKit,
                this.playerRoot,
                this.runEndTracker,
                this.runMetaBootstrap,
                this.signalBus);
        }

        private void BindLifecycleToApplication()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.applicationService != null && this.driver != null)
            {
                this.applicationService.BindRunLifecycle(this.driver);
            }
        }

        private void UnbindLifecycleFromApplication()
        {
            if (this.applicationService != null
                && ReferenceEquals(this.applicationService.RunLifecycle, this.driver))
            {
                this.applicationService.BindRunLifecycle(null);
            }
        }

        private void ResolveDependencies()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.runSession == null)
            {
                this.runSession = this.applicationService?.RunSession as RunSession;
            }

            if (this.signalBus == null)
            {
                this.signalBus = this.applicationService?.SignalBus as ScriptableSignalBus;
            }

            if (this.defaultStarterKit == null)
            {
                this.defaultStarterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }

            if (this.playerRoot == null)
            {
                this.playerRoot = this.applicationService?.PlayerRoot;
            }

            this.driver?.UpdateResolvedDependencies(
                this.runSession,
                this.defaultStarterKit,
                this.playerRoot,
                this.runEndTracker,
                this.runMetaBootstrap,
                this.signalBus);
        }
    }
}
