using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Process manager for a linear encounter chain with additive scene loads on <see cref="RoomSceneLoader"/>.
    /// Lives on the persistent Gameplay scene; Hub entry calls <see cref="BeginRunAsync"/>.
    /// </summary>
    public sealed class RunController : MonoBehaviour
    {
        [Header("Chain")]
        [SerializeField]
        private EncounterChainDefinition encounterChainDefinition;

        [SerializeField]
        private int keepBehind = 1;

        [SerializeField]
        private int preloadAhead = 2;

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

        private EncounterChain chain;
        private RoomSceneLoader roomLoader;
        private int currentChainIndex;
        private int wiredAdvanceTargetIndex = -1;
        private bool runActive;
        private bool bossEncounterReached;
        private bool beginInProgress;
        private Gate wiredGate;
        private RoomModule wiredRoom;

        public bool RunActive => this.runActive;

        public int CurrentChainIndex => this.currentChainIndex;

        public RoomSceneLoader RoomLoader => this.roomLoader;

        private void Start()
        {
            this.ResolveDependencies();
            if (this.beginOnStart)
            {
                _ = this.BeginRunAsync(this.defaultStarterKit);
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

                RunSceneLoader.EnsureGameplayLoadedAdditive();

                this.chain = new EncounterChain(this.encounterChainDefinition);
                this.roomLoader = new RoomSceneLoader();
                this.currentChainIndex = this.chain.StartHubIndex;
                this.bossEncounterReached = false;
                this.runActive = true;

                await this.RegisterStartHubIfPresentAsync();
                this.OpenTraversalForIndex(this.currentChainIndex);
                await this.EnsurePreloadWindowAsync();
                this.WireAdvanceListener();
                await this.EnsureTrailingHubAfterBossIfNeededAsync();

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
            this.chain = null;
            this.roomLoader = null;
            RunSceneLoader.LoadHub();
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

                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var alignTo = index == this.currentChainIndex + 1 ? previous : this.roomLoader.TryGet(index - 1, out var prior) ? prior : previous;
                var loadedModule = await this.roomLoader.EnsureLoadedAsync(index, sceneName, alignTo);
                if (loadedModule != null)
                {
                    this.OpenTraversalForIndex(index);
                    previous = loadedModule;
                }
            }

            await this.roomLoader.UnloadOutsideWindowAsync(this.currentChainIndex, this.keepBehind, this.preloadAhead);
        }

        private void WireAdvanceListener()
        {
            this.UnwireAdvanceListener();
            var targetIndex = this.currentChainIndex + 1;
            if (targetIndex >= this.chain.Count)
            {
                this.wiredAdvanceTargetIndex = -1;
                return;
            }

            this.wiredAdvanceTargetIndex = targetIndex;
            var roomType = this.chain.GetRoomType(targetIndex);

            if (roomType == RoomType.Gate && this.roomLoader.TryGetGate(targetIndex, out var gate))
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

            if (this.roomLoader.TryGetRoom(targetIndex, out var room))
            {
                this.wiredRoom = room;
                room.PlayerEntered += this.OnRoomPlayerEntered;

                // Same race for Gap/Horde/etc.: player can walk in while EnsurePreloadWindowAsync awaits.
                if (room.IsPlayerInside())
                {
                    this.OnRoomPlayerEntered(room);
                }
            }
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
            if (!this.runActive || this.wiredAdvanceTargetIndex < 0)
            {
                return;
            }

            _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
        }

        private void OnRoomPlayerEntered(RoomModule room)
        {
            if (!this.runActive || this.wiredAdvanceTargetIndex < 0 || room == null)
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
                this.CompleteRunWalkout();
                return;
            }

            _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
        }

        private async Task AdvanceToIndexAsync(int newIndex)
        {
            if (!this.runActive || newIndex <= this.currentChainIndex || newIndex >= this.chain.Count)
            {
                return;
            }

            this.UnwireAdvanceListener();
            this.currentChainIndex = newIndex;

            if (this.chain.GetRoomType(newIndex) == RoomType.Boss)
            {
                this.bossEncounterReached = true;
            }

            this.OpenTraversalForIndex(newIndex);
            await this.EnsureTrailingHubAfterBossIfNeededAsync();
            await this.EnsurePreloadWindowAsync();
            this.WireAdvanceListener();

            Debug.Log($"[RunController] Advanced to chain index {newIndex} ({this.chain.GetRoomType(newIndex)}).");
        }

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

            if (this.roomLoader.TryGet(trailingHub, out _))
            {
                return;
            }

            if (!this.roomLoader.TryGet(bossIndex, out var bossModule) || bossModule == null)
            {
                return;
            }

            var hubScene = this.chain.GetSceneName(trailingHub);
            var hubModule = await this.roomLoader.EnsureLoadedAsync(trailingHub, hubScene, bossModule);
            if (hubModule != null)
            {
                this.OpenTraversalForIndex(trailingHub);
            }
        }

        private void OpenTraversalForIndex(int index)
        {
            var roomType = this.chain.GetRoomType(index);
            if (roomType == RoomType.Gate && this.roomLoader.TryGetGate(index, out var gate))
            {
                gate.ForceOpenDoors();
                gate.SetThroatArmed(true);
                return;
            }

            if (this.roomLoader.TryGetGate(index, out var gateOnModule))
            {
                gateOnModule.ForceOpenDoors();
            }
        }

        private void CompleteRunWalkout()
        {
            Debug.Log("[RunController] Player entered trailing Hub — completing run.");
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            if (tracker == null)
            {
                return;
            }

            if (tracker.PendingBossVictory)
            {
                tracker.CompleteBossVictory();
                return;
            }

            tracker.EndRun(RunOutcome.Victory);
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

            if (this.defaultStarterKit == null)
            {
                this.defaultStarterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }
        }
    }
}
