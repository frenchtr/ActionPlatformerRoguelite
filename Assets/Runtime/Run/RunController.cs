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
                observation = PacingObservation.FromSample(sample);
            }

            this.driver.TickPacing(Time.deltaTime, observation);

            // #region agent log
            // H1 probe: fighting in Horde_02 while chain index still behind → Gate@5 never in window.
            try
            {
                var _loader = this.driver.Streamer;
                var _nav = this.driver.Navigator;
                var _chain = _nav != null ? _nav.Chain : null;
                if (_loader == null || _chain == null)
                {
                    return;
                }

                var _player = this.playerRoot;
                if (_player == null)
                {
                    var tagged = GameObject.FindGameObjectWithTag("Player");
                    _player = tagged != null ? tagged.transform : null;
                }

                if (_player == null || !_loader.TryGet(4, out var _h2) || _h2 == null)
                {
                    return;
                }

                var _playerPos = _player.position;
                var _next = _h2.NextCoupler != null ? _h2.NextCoupler.Position : _h2.transform.position + Vector3.right * 30f;
                if (_playerPos.x < _h2.transform.position.x - 25f || _playerPos.x > _next.x + 15f)
                {
                    return;
                }

                if (Time.frameCount % 30 != 0)
                {
                    return;
                }

                var _has5 = _loader.TryGet(5, out var _g5);
                var _under = "none";
                if (Physics.Raycast(_playerPos + Vector3.up, Vector3.down, out var _hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    _under = _hit.collider.name + "@" + _hit.collider.transform.root.name + "#" + _hit.collider.gameObject.scene.name;
                }

                System.IO.File.AppendAllText(
                    "/opt/cursor/logs/debug.log",
                    "{\"hypothesisId\":\"H1\",\"location\":\"RunController.LateUpdate:horde2Probe\",\"message\":\"player near Horde_02\",\"data\":{\"currentIndex\":" + _nav.CurrentChainIndex + ",\"wiredTarget\":" + _nav.WiredAdvanceTargetIndex + ",\"playerPos\":\"" + _playerPos.ToString("F2") + "\",\"horde2Pos\":\"" + _h2.transform.position.ToString("F2") + "\",\"nextCoupler\":\"" + _next.ToString("F2") + "\",\"hasGate5\":" + _has5.ToString().ToLower() + ",\"gate5Pos\":\"" + (_has5 && _g5 != null ? _g5.transform.position.ToString("F2") : "n/a") + "\",\"underFeet\":\"" + _under + "\",\"windowMax\":" + (_nav.CurrentChainIndex + this.preloadAhead) + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion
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

        public float CurrentEnemyHealthMultiplier =>
            this.driver != null ? this.driver.CurrentEnemyHealthMultiplier : 1f;

        public float CurrentEnemyDamageMultiplier =>
            this.driver != null ? this.driver.CurrentEnemyDamageMultiplier : 1f;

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
