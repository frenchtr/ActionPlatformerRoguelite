using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// MonoBehaviour adapter for run lifecycle. Holds serialized wiring and forwards to
    /// <see cref="RunDriver"/>. Process entry lives on the persistent Gameplay scene.
    /// </summary>
    public sealed class RunController : MonoBehaviour, IRunLifecycle, ISerializationCallbackReceiver
    {
        [Header("Chain")]
        [SerializeField]
        private RunRoomSequenceRecipe roomSequenceRecipe;

        [SerializeField]
        [Tooltip("Legacy fixed chain used only when Room Sequence Recipe is unset.")]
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
        private SceneReference hubWestGateScene = new SceneReference("Gate");

        [SerializeField]
        [HideInInspector]
        private string hubWestGateSceneName;

        [Header("Room pacing")]
        [SerializeField]
        [Tooltip("Utility scores and intensity for the rooms offered next.")]
        private RoomPacingSettings roomPacing = RoomPacingSettings.Default;

        [Header("Run")]
        [SerializeField]
        private bool beginOnStart;

        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition defaultStarterKit;

        [Header("Participants")]
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private Transform playerRoot;

        [Header("Dependencies")]
        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private RunDriver driver;

        public bool RunActive => this.driver != null && this.driver.RunActive;

        public int CurrentChainIndex => this.driver != null ? this.driver.CurrentChainIndex : 0;

        public ModuleStreamer Streamer => this.driver?.Streamer;

        /// <summary>Alias for agent scripts / older call sites.</summary>
        public ModuleStreamer RoomLoader => this.Streamer;

        public EncounterChainNavigator Navigator => this.driver?.Navigator;

        public EncounterChainDefinition EncounterChainDefinition =>
            this.driver?.EncounterChainDefinition ?? this.encounterChainDefinition;

        public RunRoomSequenceRecipe RoomSequenceRecipe =>
            this.driver?.RoomSequenceRecipe ?? this.roomSequenceRecipe;

        private void LateUpdate()
        {
            if (this.driver == null || !this.driver.RunActive)
            {
                return;
            }

            var observation = default(PacingObservation);
            if (this.driver.ThreatAllowed)
            {
                var sample = IntensityField.Measure(this.playerRoot, this.driver.PacingSettings.SurroundRadius);
                observation = PacingObservation.FromSample(sample).WithCommand(this.ReadCommand());
            }

            this.driver.TickPacing(Time.deltaTime, observation);
        }

        private void Awake()
        {
            this.EnsureDriver();
            PlayableBoundsKillShell.EnsureExists(this.transform);
            RoomEnemyContainment.EnsureExists(this.transform);
        }

        private void OnEnable()
        {
            this.EnsureDriver().OnEnable();
        }

        private void OnDisable()
        {
            this.driver?.OnDisable();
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

        /// <summary>
        /// Re-arms the advance seam after Crossroads promotes a branch candidate into the chain.
        /// </summary>
        public Task RewireSeamAsync()
        {
            return this.EnsureDriver().RewireSeamAsync();
        }

        public Task ReturnHomeAsync()
        {
            return this.EnsureDriver().ReturnHomeAsync();
        }

        public bool EndlessActive => this.driver != null && this.driver.EndlessActive;

        public float CurrentEnemyStatMultiplier =>
            this.driver != null ? this.driver.CurrentEnemyStatMultiplier : 1f;

        public Task ContinueEndlessAsync()
        {
            return this.EnsureDriver().ContinueEndlessAsync();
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
            this.ResolvePlayerRoot();
            this.EnsureRoomSequenceRecipe();

            this.driver.Configure(
                this.encounterChainDefinition,
                this.roomSequenceRecipe,
                this.keepBehind,
                this.preloadAhead,
                this.preloadHubWestGate,
                this.preloadTrailingHubEastGate,
                this.ResolveHubWestGateSceneName(),
                this.beginOnStart,
                this.runSession,
                this.defaultStarterKit,
                this.playerRoot,
                this.runEndTracker,
                this.runMetaBootstrap,
                this.signalBus);
            this.driver.PacingSettings = this.roomPacing.ResolveUnset();
        }

        private void ResolveDependencies()
        {
            if (this.defaultStarterKit == null)
            {
                this.defaultStarterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }

            this.ResolvePlayerRoot();

            this.driver?.UpdateResolvedDependencies(
                this.runSession,
                this.defaultStarterKit,
                this.playerRoot,
                this.runEndTracker,
                this.runMetaBootstrap,
                this.signalBus);
        }

        private void ResolvePlayerRoot()
        {
            if (this.playerRoot == null)
            {
                this.playerRoot = this.playerService?.Player?.Root;
            }
        }

        private CharacterCommand ReadCommand()
        {
            if (this.playerRoot == null)
            {
                return default;
            }

            var movement = this.playerRoot.GetComponent<CharacterMovementController>()
                ?? this.playerRoot.GetComponentInChildren<CharacterMovementController>(true);
            var source = movement != null ? movement.CommandSource : null;
            if (source == null)
            {
                source = this.playerRoot.GetComponent<CharacterCommandSource>()
                    ?? this.playerRoot.GetComponentInChildren<CharacterCommandSource>(true);
            }

            return source != null ? source.LastCommand : default;
        }

        private void EnsureRoomSequenceRecipe()
        {
            if (this.roomSequenceRecipe != null)
            {
                return;
            }

            this.roomSequenceRecipe = Resources.Load<RunRoomSequenceRecipe>("DefaultRunRoomSequenceRecipe");
            if (this.roomSequenceRecipe != null)
            {
                Debug.LogWarning(
                    "[RunController] roomSequenceRecipe was unset; loaded Resources/DefaultRunRoomSequenceRecipe.",
                    this);
                return;
            }

            Debug.LogError(
                "[RunController] roomSequenceRecipe is not assigned — runs will use the legacy fixed chain.",
                this);
        }

        public void OnBeforeSerialize()
        {
            this.MigrateHubWestGateScene();
        }

        public void OnAfterDeserialize()
        {
            this.MigrateHubWestGateScene();
        }

        private void MigrateHubWestGateScene()
        {
            if (!this.hubWestGateScene.IsAssigned && !string.IsNullOrEmpty(this.hubWestGateSceneName))
            {
                this.hubWestGateScene = new SceneReference(this.hubWestGateSceneName);
            }

            if (this.hubWestGateScene.IsAssigned)
            {
                this.hubWestGateSceneName = string.Empty;
            }
        }

        private string ResolveHubWestGateSceneName()
        {
            if (this.hubWestGateScene.IsAssigned)
            {
                return this.hubWestGateScene.SceneName;
            }

            return string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
        }
    }
}
