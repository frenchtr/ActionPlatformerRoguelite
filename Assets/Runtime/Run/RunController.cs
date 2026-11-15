using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Process manager for a linear encounter chain with additive scene loads on <see cref="RoomSceneLoader"/>.
    /// Lives on the persistent Gameplay scene. Leaving any Hub through the first Gate begins a run;
    /// boss clear ends it; trailing Hub re-anchors the chain so loops can continue forever.
    /// </summary>
    public sealed class RunController : MonoBehaviour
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
        [Tooltip("When the start Hub is present, also load a Gate snapped onto the Hub's west (previous) coupler so the left entrance is not an open gap.")]
        private bool preloadHubWestGate = true;

        [SerializeField]
        [Tooltip("When the trailing Hub is loaded after the boss walkout, also load a Gate snapped onto the Hub's east (next) coupler so the right exit is not an open gap.")]
        private bool preloadTrailingHubEastGate = true;

        [SerializeField]
        [Tooltip("Scene used for both start-Hub west and trailing-Hub east open-end plugs.")]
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
        private ScriptableSignalBus signalBus;

        private EncounterChain chain;
        private RoomSceneLoader roomLoader;
        private int currentChainIndex;
        private int wiredAdvanceTargetIndex = -1;
        private bool runActive;
        private bool bossEncounterReached;
        private bool beginInProgress;
        private bool reanchorInProgress;
        private bool pendingPostVictoryReanchor;
        private Task prepareTask;
        private Gate wiredGate;
        private RoomModule wiredRoom;
        private bool subscribedToRunEnded;

        public bool RunActive => this.runActive;

        public int CurrentChainIndex => this.currentChainIndex;

        public RoomSceneLoader RoomLoader => this.roomLoader;

        private void OnEnable()
        {
            this.TrySubscribeRunEnded();
        }

        private void OnDisable()
        {
            this.UnsubscribeRunEnded();
        }

        private void Start()
        {
            this.ResolveDependencies();
            this.TrySubscribeRunEnded();
            if (this.beginOnStart)
            {
                _ = this.BeginRunAsync(this.defaultStarterKit);
                return;
            }

            // Hub boots with Gameplay additive — preload neighbors / west plug before Begin Run
            // so entrances are not open gaps into empty space.
            if ((this.preloadAhead > 0 || this.preloadHubWestGate)
                && TryFindStartHubLevelModule(out _, out _))
            {
                _ = this.EnsureChainPreparedAsync();
            }
        }

        public async Task BeginRunAsync(StarterKitDefinition starterKit)
        {
            if (this.beginInProgress || this.runActive)
            {
                return;
            }

            if (this.encounterChainDefinition == null)
            {
                Debug.LogError("[RunController] EncounterChainDefinition is not assigned.", this);
                return;
            }

            this.beginInProgress = true;
            try
            {
                this.ResolveDependencies();

                var kit = starterKit != null ? starterKit : this.defaultStarterKit;
                if (kit != null && this.runSession != null)
                {
                    this.runSession.BeginRun(kit);
                }

                this.runEndTracker?.Tracker?.ResetForNewRun();

                RunSceneLoader.EnsureGameplayLoadedAdditive();

                await this.EnsureChainPreparedAsync();
                if (this.roomLoader == null || this.chain == null)
                {
                    return;
                }

                this.bossEncounterReached = false;
                this.runActive = true;

                await this.EnsurePreloadWindowAsync();
                await this.EnsureTrailingHubAfterBossIfNeededAsync();
                await this.EnsureTrailingHubEastGateAsync();
                this.WireAdvanceListener();

                Debug.Log($"[RunController] Run began at chain index {this.currentChainIndex}.");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        public async Task RecoverFromDeathAsync()
        {
            this.UnwireAdvanceListener();
            if (this.roomLoader != null)
            {
                await this.roomLoader.UnloadAllAsync();
            }

            this.runActive = false;
            this.currentChainIndex = 0;
            this.bossEncounterReached = false;
            this.pendingPostVictoryReanchor = false;
            this.chain = null;
            this.roomLoader = null;
            this.prepareTask = null;
            RunSceneLoader.LoadHub();
        }

        /// <summary>
        /// Registers the start Hub (if already loaded) and loads <see cref="preloadAhead"/> neighbors.
        /// Safe to call from Start and again from <see cref="BeginRunAsync"/> — reuses the same loader.
        /// </summary>
        private Task EnsureChainPreparedAsync()
        {
            if (this.prepareTask != null)
            {
                return this.prepareTask;
            }

            this.prepareTask = this.PrepareChainAndPreloadAsync();
            return this.prepareTask;
        }

        private async Task PrepareChainAndPreloadAsync()
        {
            if (this.encounterChainDefinition == null)
            {
                Debug.LogError("[RunController] EncounterChainDefinition is not assigned.", this);
                this.prepareTask = null;
                return;
            }

            if (this.roomLoader == null || this.chain == null)
            {
                this.chain = new EncounterChain(this.encounterChainDefinition);
                this.roomLoader = new RoomSceneLoader();
                this.currentChainIndex = this.chain.StartHubIndex;
                await this.RegisterStartHubIfPresentAsync();
            }

            await this.EnsureHubWestGateAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastGateAsync();
            this.WireAdvanceListener();
            Debug.Log(
                $"[RunController] Preload ready at hub index {this.currentChainIndex} " +
                $"(ahead={this.preloadAhead}, westGate={this.roomLoader.HasHubWestPlug}, " +
                $"eastGate={this.roomLoader.HasHubEastPlug}, loaded={this.roomLoader.LoadedCount}).");
        }

        private async Task EnsureHubWestGateAsync()
        {
            if (!this.preloadHubWestGate || this.roomLoader == null)
            {
                return;
            }

            if (!this.roomLoader.TryGet(this.chain.StartHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.roomLoader.EnsureHubWestPlugAsync(sceneName, hub);
        }

        private async Task RegisterStartHubIfPresentAsync()
        {
            if (TryFindStartHubLevelModule(out var hubModule, out var hubScene))
            {
                this.roomLoader.RegisterExisting(this.chain.StartHubIndex, hubScene, hubModule);
                return;
            }

            var entry = this.chain.GetSceneName(this.chain.StartHubIndex);
            await this.roomLoader.EnsureLoadedAsync(this.chain.StartHubIndex, entry, null);
        }

        private static bool TryFindStartHubLevelModule(out LevelModule module, out Scene scene)
        {
            module = null;
            scene = default;

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidateScene = SceneManager.GetSceneAt(i);
                if (!candidateScene.isLoaded || candidateScene.name != RunSceneLoader.HubSceneName)
                {
                    continue;
                }

                var roots = candidateScene.GetRootGameObjects();
                for (var r = 0; r < roots.Length; r++)
                {
                    var root = roots[r];
                    if (root == null)
                    {
                        continue;
                    }

                    var found = root.GetComponent<LevelModule>() ?? root.GetComponentInChildren<LevelModule>(true);
                    if (found != null)
                    {
                        module = found;
                        scene = candidateScene;
                        return true;
                    }
                }
            }

            return false;
        }

        private async Task EnsurePreloadWindowAsync()
        {
            var previous = this.roomLoader.TryGet(this.currentChainIndex, out var currentModule)
                ? currentModule
                : null;

            // #region agent log
            try { var _sb = new System.Text.StringBuilder(); for (var _i = 0; _i < this.chain.Count; _i++) { if (this.roomLoader.TryGet(_i, out _)) { if (_sb.Length > 0) _sb.Append(','); _sb.Append(_i); } } System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RunController.cs:EnsurePreloadWindowAsync:entry\",\"message\":\"preload window start\",\"data\":{\"currentIndex\":" + this.currentChainIndex + ",\"preloadAhead\":" + this.preloadAhead + ",\"keepBehind\":" + this.keepBehind + ",\"hasCurrent\":" + (currentModule != null).ToString().ToLower() + ",\"loadedIndices\":\"" + _sb + "\",\"runActive\":" + this.runActive.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            for (var index = this.currentChainIndex + 1;
                 index <= this.currentChainIndex + this.preloadAhead && index < this.chain.Count;
                 index++)
            {
                if (this.roomLoader.TryGet(index, out _))
                {
                    if (this.roomLoader.TryGet(index, out var loaded))
                    {
                        previous = loaded;
                    }

                    // #region agent log
                    try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RunController.cs:EnsurePreloadWindowAsync:skip\",\"message\":\"already loaded\",\"data\":{\"index\":" + index + ",\"scene\":\"" + this.chain.GetSceneName(index) + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                    // #endregion
                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var alignTo = index == this.currentChainIndex + 1 ? previous : this.roomLoader.TryGet(index - 1, out var prior) ? prior : previous;
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RunController.cs:EnsurePreloadWindowAsync:load\",\"message\":\"attempting load\",\"data\":{\"index\":" + index + ",\"scene\":\"" + sceneName + "\",\"alignToNull\":" + (alignTo == null).ToString().ToLower() + ",\"alignToScene\":\"" + (alignTo != null ? alignTo.gameObject.scene.name : "") + "\",\"alignNextNull\":" + (alignTo == null || alignTo.NextCoupler == null).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                var loadedModule = await this.roomLoader.EnsureLoadedAsync(index, sceneName, alignTo);
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RunController.cs:EnsurePreloadWindowAsync:loaded\",\"message\":\"load result\",\"data\":{\"index\":" + index + ",\"scene\":\"" + sceneName + "\",\"ok\":" + (loadedModule != null).ToString().ToLower() + ",\"pos\":\"" + (loadedModule != null ? loadedModule.transform.position.ToString("F2") : "null") + "\",\"prevCouplerNull\":" + (loadedModule == null || loadedModule.PreviousCoupler == null).ToString().ToLower() + ",\"nextCouplerNull\":" + (loadedModule == null || loadedModule.NextCoupler == null).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ",\"runId\":\"pre-fix\"}\n"); } catch { }
                // #endregion
                if (loadedModule != null)
                {
                    previous = loadedModule;
                }
            }

            await this.roomLoader.UnloadOutsideWindowAsync(this.currentChainIndex, this.keepBehind, this.preloadAhead);

            // #region agent log
            try { var _sb2 = new System.Text.StringBuilder(); for (var _i = 0; _i < this.chain.Count; _i++) { if (this.roomLoader.TryGet(_i, out _)) { if (_sb2.Length > 0) _sb2.Append(','); _sb2.Append(_i); } } var _has5 = this.roomLoader.TryGet(5, out var _m5); var _hasGate5 = this.roomLoader.TryGetGate(5, out _); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"E\",\"location\":\"RunController.cs:EnsurePreloadWindowAsync:exit\",\"message\":\"after unload window\",\"data\":{\"currentIndex\":" + this.currentChainIndex + ",\"loadedIndices\":\"" + _sb2 + "\",\"hasIndex5\":" + _has5.ToString().ToLower() + ",\"hasGate5\":" + _hasGate5.ToString().ToLower() + ",\"index5Pos\":\"" + (_has5 && _m5 != null ? _m5.transform.position.ToString("F2") : "n/a") + "\",\"loadedCount\":" + this.roomLoader.LoadedCount + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
        }

        private void LateUpdate()
        {
            // Catch Hub arrival if the player walked through during a preload await
            // (enter trigger missed because the listener was not wired yet).
            this.TryCatchUpTrailingHubArrival();
        }

        private void WireAdvanceListener()
        {
            this.UnwireAdvanceListener();
            var targetIndex = this.currentChainIndex + 1;
            if (targetIndex >= this.chain.Count)
            {
                this.wiredAdvanceTargetIndex = -1;
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"B\",\"location\":\"RunController.cs:WireAdvanceListener\",\"message\":\"no next target (end of chain)\",\"data\":{\"currentIndex\":" + this.currentChainIndex + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return;
            }

            this.wiredAdvanceTargetIndex = targetIndex;
            var roomType = this.chain.GetRoomType(targetIndex);
            var hasModule = this.roomLoader.TryGet(targetIndex, out var targetModule);
            var hasGate = this.roomLoader.TryGetGate(targetIndex, out var gate);
            var hasRoom = this.roomLoader.TryGetRoom(targetIndex, out var room);

            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"B\",\"location\":\"RunController.cs:WireAdvanceListener\",\"message\":\"wiring advance\",\"data\":{\"currentIndex\":" + this.currentChainIndex + ",\"targetIndex\":" + targetIndex + ",\"roomType\":\"" + roomType + "\",\"scene\":\"" + this.chain.GetSceneName(targetIndex) + "\",\"hasModule\":" + hasModule.ToString().ToLower() + ",\"hasGate\":" + hasGate.ToString().ToLower() + ",\"hasRoom\":" + hasRoom.ToString().ToLower() + ",\"modulePos\":\"" + (hasModule && targetModule != null ? targetModule.transform.position.ToString("F2") : "n/a") + "\",\"runActive\":" + this.runActive.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            if (roomType == RoomType.Gate && hasGate)
            {
                this.wiredGate = gate;
                gate.SetThroatArmed(true);
                gate.PlayerPassedThroat += this.OnGatePlayerPassedThroat;

                // Player may already be inside the throat after a preload await — don't wait for re-enter.
                if (gate.IsPlayerInThroat())
                {
                    this.OnGatePlayerPassedThroat(gate);
                }

                return;
            }

            if (hasRoom)
            {
                this.wiredRoom = room;
                room.PlayerEntered += this.OnRoomPlayerEntered;

                // Same race for Horde/etc.: player can walk in while EnsurePreloadWindowAsync awaits.
                // Also treat "already past the Hub entrance" as arrival for trailing-Hub walkout.
                if (room.IsPlayerInside() || this.IsPlayerOnOrPastRoom(room))
                {
                    this.OnRoomPlayerEntered(room);
                }

                return;
            }

            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"B\",\"location\":\"RunController.cs:WireAdvanceListener:FAIL\",\"message\":\"failed to wire gate or room\",\"data\":{\"targetIndex\":" + targetIndex + ",\"roomType\":\"" + roomType + "\",\"hasModule\":" + hasModule.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
        }

        private void TryCatchUpTrailingHubArrival()
        {
            if (!this.pendingPostVictoryReanchor
                || this.reanchorInProgress
                || this.beginInProgress
                || this.chain == null
                || this.roomLoader == null)
            {
                return;
            }

            var trailingHub = this.chain.TrailingHubIndex;
            if (this.currentChainIndex < trailingHub - 1)
            {
                return;
            }

            if (!this.roomLoader.TryGet(trailingHub, out var hub) || hub == null)
            {
                return;
            }

            if (!this.IsPlayerOnOrPastHub(hub))
            {
                return;
            }

            _ = this.OnTrailingHubEnteredAsync();
        }

        private bool IsPlayerOnOrPastRoom(RoomModule room)
        {
            if (room == null || this.chain == null)
            {
                return false;
            }

            if (this.wiredAdvanceTargetIndex != this.chain.TrailingHubIndex)
            {
                return false;
            }

            var module = room.LevelModule;
            return module != null && this.IsPlayerOnOrPastHub(module);
        }

        private bool IsPlayerOnOrPastHub(LevelModule hub)
        {
            if (hub == null || !this.TryGetPlayerPosition(out var playerPos))
            {
                return false;
            }

            var previous = hub.PreviousCoupler;
            if (previous == null)
            {
                return false;
            }

            // Side-view: once the player crosses the Hub's west coupler they are on/past the Hub.
            return playerPos.x >= previous.Position.x;
        }

        private bool TryGetPlayerPosition(out Vector3 position)
        {
            if (this.playerRoot == null)
            {
                this.playerRoot = this.FindPlayerRoot();
            }

            if (this.playerRoot != null)
            {
                position = this.playerRoot.position;
                return true;
            }

            position = default;
            return false;
        }

        private Transform FindPlayerRoot()
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }

        private void UnwireAdvanceListener()
        {
            if (this.wiredGate != null)
            {
                this.wiredGate.PlayerPassedThroat -= this.OnGatePlayerPassedThroat;
                this.wiredGate = null;
            }

            if (this.wiredRoom != null)
            {
                this.wiredRoom.PlayerEntered -= this.OnRoomPlayerEntered;
                this.wiredRoom = null;
            }

            this.wiredAdvanceTargetIndex = -1;
        }

        private void OnGatePlayerPassedThroat(Gate gate)
        {
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"K\",\"location\":\"RunController.cs:OnGatePlayerPassedThroat\",\"message\":\"throat passed\",\"data\":{\"wiredTarget\":" + this.wiredAdvanceTargetIndex + ",\"current\":" + this.currentChainIndex + ",\"runActive\":" + this.runActive.ToString().ToLower() + ",\"beginInProgress\":" + this.beginInProgress.ToString().ToLower() + ",\"reanchorInProgress\":" + this.reanchorInProgress.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            if (this.wiredAdvanceTargetIndex < 0 || this.beginInProgress || this.reanchorInProgress)
            {
                return;
            }

            if (this.IsHubExitGateTarget() && !this.runActive)
            {
                _ = this.BeginNextRunFromHubGateAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.wiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
            }
        }

        private void OnRoomPlayerEntered(RoomModule room)
        {
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"K\",\"location\":\"RunController.cs:OnRoomPlayerEntered\",\"message\":\"advance room enter\",\"data\":{\"wiredTarget\":" + this.wiredAdvanceTargetIndex + ",\"current\":" + this.currentChainIndex + ",\"roomId\":\"" + (room != null ? room.RoomId : "") + "\",\"roomScene\":\"" + (room != null ? room.gameObject.scene.name : "") + "\",\"runActive\":" + this.runActive.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            if (this.wiredAdvanceTargetIndex < 0 || room == null || this.beginInProgress || this.reanchorInProgress)
            {
                return;
            }

            if (this.roomLoader.TryGetRoom(this.wiredAdvanceTargetIndex, out var targetRoom)
                && !ReferenceEquals(room, targetRoom))
            {
                return;
            }

            if (this.wiredAdvanceTargetIndex == this.chain.TrailingHubIndex)
            {
                _ = this.OnTrailingHubEnteredAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.wiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
            }
        }

        private bool IsHubExitGateTarget()
        {
            if (this.chain == null || this.wiredAdvanceTargetIndex < 0)
            {
                return false;
            }

            if (this.chain.GetRoomType(this.currentChainIndex) != RoomType.Hub)
            {
                return false;
            }

            return this.chain.GetRoomType(this.wiredAdvanceTargetIndex) == RoomType.Gate;
        }

        private bool CanAdvanceDuringWalkout(int newIndex)
        {
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            if (tracker == null || !tracker.HasEnded || !this.bossEncounterReached)
            {
                return false;
            }

            return newIndex > this.currentChainIndex && newIndex <= this.chain.TrailingHubIndex;
        }

        private async Task BeginNextRunFromHubGateAsync()
        {
            if (this.beginInProgress || this.runActive || this.wiredAdvanceTargetIndex < 0)
            {
                return;
            }

            this.beginInProgress = true;
            try
            {
                this.ResolveDependencies();

                var kit = this.defaultStarterKit;
                if (kit != null && this.runSession != null)
                {
                    this.runSession.BeginRun(kit);
                }

                this.runEndTracker?.Tracker?.ResetForNewRun();
                this.bossEncounterReached = false;
                this.runActive = true;

                var gateIndex = this.wiredAdvanceTargetIndex;
                await this.AdvanceToIndexAsync(gateIndex);
                Debug.Log($"[RunController] New run began via Hub exit Gate at index {gateIndex}.");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        private async Task AdvanceToIndexAsync(int newIndex)
        {
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"B\",\"location\":\"RunController.cs:AdvanceToIndexAsync:entry\",\"message\":\"advance requested\",\"data\":{\"from\":" + this.currentChainIndex + ",\"to\":" + newIndex + ",\"runActive\":" + this.runActive.ToString().ToLower() + ",\"beginInProgress\":" + this.beginInProgress.ToString().ToLower() + ",\"reanchorInProgress\":" + this.reanchorInProgress.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            if (newIndex <= this.currentChainIndex || newIndex >= this.chain.Count)
            {
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"B\",\"location\":\"RunController.cs:AdvanceToIndexAsync:reject\",\"message\":\"index out of range or not forward\",\"data\":{\"from\":" + this.currentChainIndex + ",\"to\":" + newIndex + ",\"count\":" + this.chain.Count + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return;
            }

            if (!this.runActive && !this.CanAdvanceDuringWalkout(newIndex))
            {
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"D\",\"location\":\"RunController.cs:AdvanceToIndexAsync:blocked\",\"message\":\"advance blocked (run inactive / walkout)\",\"data\":{\"from\":" + this.currentChainIndex + ",\"to\":" + newIndex + ",\"runActive\":" + this.runActive.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return;
            }

            this.UnwireAdvanceListener();
            this.currentChainIndex = newIndex;

            if (this.chain.GetRoomType(newIndex) == RoomType.Boss)
            {
                this.bossEncounterReached = true;
            }

            await this.EnsureTrailingHubAfterBossIfNeededAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastGateAsync();
            this.WireAdvanceListener();

            // #region agent log
            try { var _ok5 = this.roomLoader.TryGet(5, out var _gm5); var _ok6 = this.roomLoader.TryGet(6, out var _em6); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"F\",\"location\":\"RunController.cs:AdvanceToIndexAsync:done\",\"message\":\"advance complete\",\"data\":{\"newIndex\":" + newIndex + ",\"roomType\":\"" + this.chain.GetRoomType(newIndex) + "\",\"wiredTarget\":" + this.wiredAdvanceTargetIndex + ",\"hasGate5\":" + _ok5.ToString().ToLower() + ",\"gate5Pos\":\"" + (_ok5 && _gm5 != null ? _gm5.transform.position.ToString("F2") : "n/a") + "\",\"hasElite6\":" + _ok6.ToString().ToLower() + ",\"elite6Pos\":\"" + (_ok6 && _em6 != null ? _em6.transform.position.ToString("F2") : "n/a") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            Debug.Log($"[RunController] Advanced to chain index {newIndex} ({this.chain.GetRoomType(newIndex)}).");
        }

        private async Task OnTrailingHubEnteredAsync()
        {
            if (this.reanchorInProgress)
            {
                return;
            }

            this.UnwireAdvanceListener();
            this.currentChainIndex = this.chain.TrailingHubIndex;
            this.runActive = false;

            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            if (tracker != null && !tracker.HasEnded)
            {
                // Boss reward draft may still be open — re-anchor once victory ends.
                Debug.Log("[RunController] Entered trailing Hub before run end — waiting to re-anchor.");
                return;
            }

            Debug.Log("[RunController] Entered trailing Hub — re-anchoring chain for next run.");
            await this.ReanchorChainOnCurrentHubAsync();
        }

        private async Task ReanchorChainOnCurrentHubAsync()
        {
            if (this.reanchorInProgress)
            {
                return;
            }

            if (this.encounterChainDefinition == null || this.roomLoader == null || this.chain == null)
            {
                return;
            }

            if (!this.roomLoader.TryGet(this.currentChainIndex, out var hub) || hub == null)
            {
                Debug.LogError("[RunController] Cannot re-anchor — current Hub module missing.", this);
                return;
            }

            this.reanchorInProgress = true;
            try
            {
                this.UnwireAdvanceListener();
                await this.roomLoader.ReanchorKeepingModuleAsStartAsync(hub);

                this.chain = new EncounterChain(this.encounterChainDefinition);
                this.currentChainIndex = this.chain.StartHubIndex;
                this.bossEncounterReached = false;
                this.runActive = false;
                this.prepareTask = Task.CompletedTask;
                this.pendingPostVictoryReanchor = false;

                await this.EnsureHubWestGateAsync();
                await this.EnsurePreloadWindowAsync();
                this.WireAdvanceListener();

                Debug.Log(
                    $"[RunController] Re-anchored encounter chain on Hub as index 0 " +
                    $"(ahead={this.preloadAhead}, westGate={this.roomLoader.HasHubWestPlug}, loaded={this.roomLoader.LoadedCount}).");
            }
            finally
            {
                this.reanchorInProgress = false;
            }
        }

        /// <summary>
        /// Once the boss is reached, ensure the walkout path (e.g. Boss → Gate → Hub) is loaded
        /// and coupler-aligned in order — never snap Hub directly onto Boss when intermediates exist.
        /// </summary>
        private async Task EnsureTrailingHubAfterBossIfNeededAsync()
        {
            var bossIndex = this.chain.FindFirstIndex(RoomType.Boss);
            if (bossIndex < 0)
            {
                return;
            }

            var trailingHub = this.chain.TrailingHubIndex;
            if (this.currentChainIndex < bossIndex && !this.bossEncounterReached)
            {
                return;
            }

            if (!this.roomLoader.TryGet(bossIndex, out var previous) || previous == null)
            {
                return;
            }

            for (var index = bossIndex + 1; index <= trailingHub; index++)
            {
                if (this.roomLoader.TryGet(index, out var existing) && existing != null)
                {
                    previous = existing;
                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var loaded = await this.roomLoader.EnsureLoadedAsync(index, sceneName, previous);
                if (loaded == null)
                {
                    return;
                }

                previous = loaded;
            }
        }

        private async Task EnsureTrailingHubEastGateAsync()
        {
            if (!this.preloadTrailingHubEastGate || this.roomLoader == null || this.chain == null)
            {
                return;
            }

            // Between-run start Hub seals east via the real chain Gate at index 1.
            if (this.currentChainIndex == this.chain.StartHubIndex
                && this.roomLoader.TryGet(this.chain.StartHubIndex + 1, out _))
            {
                return;
            }

            var trailingHubIndex = this.chain.TrailingHubIndex;
            if (!this.roomLoader.TryGet(trailingHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.roomLoader.EnsureHubEastPlugAsync(sceneName, hub, trailingHubIndex);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runActive = false;
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"D\",\"location\":\"RunController.cs:OnRunEnded\",\"message\":\"run ended\",\"data\":{\"outcome\":\"" + signal.Outcome + "\",\"currentIndex\":" + this.currentChainIndex + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
            Debug.Log($"[RunController] Run ended ({signal.Outcome}) — walkout/re-chain remains available.");

            if (signal.Outcome != RunOutcome.Victory || this.chain == null)
            {
                return;
            }

            this.pendingPostVictoryReanchor = true;
            // Hub entry may have been missed during preload; catch up now that victory is final.
            this.TryCatchUpTrailingHubArrival();
        }

        private void TrySubscribeRunEnded()
        {
            if (this.subscribedToRunEnded)
            {
                return;
            }

            this.ResolveDependencies();
            if (this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribedToRunEnded = true;
        }

        private void UnsubscribeRunEnded()
        {
            if (!this.subscribedToRunEnded || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribedToRunEnded = false;
        }

        private void ResolveDependencies()
        {
            if (this.runSession == null && ApplicationManager.Instance != null)
            {
                this.runSession = ApplicationManager.Instance.Service?.RunSession as RunSession;
            }

            if (this.runEndTracker == null)
            {
                this.runEndTracker = FindAnyObjectByType<RunEndTrackerBehaviour>();
            }

            if (this.signalBus == null && this.runEndTracker != null)
            {
                this.signalBus = this.runEndTracker.SignalBus;
            }

            if (this.defaultStarterKit == null)
            {
                this.defaultStarterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }

            if (this.playerRoot == null)
            {
                this.playerRoot = this.FindPlayerRoot();
            }
        }
    }
}
