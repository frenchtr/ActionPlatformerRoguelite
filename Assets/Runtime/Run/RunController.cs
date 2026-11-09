using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run from the Hub shell: loads rooms additively into the seamless world
    /// and ends via <see cref="RunEndTracker"/> on boss clear.
    /// Keeps a sliding window of 3 rooms (current + 2 ahead). Passed rooms permanently seal,
    /// then unload. After boss clear, Hub relocates onto the boss exit for the walk-out.
    /// </summary>
    public class RunController : MonoBehaviour
    {
        public const int PreloadAhead = 2;
        public const int KeepBehind = 0;

        [SerializeField]
        private EncounterChainDefinition chainDefinition;

        [SerializeField]
        private Transform playerRoot;

        [SerializeField]
        private Transform hubExitAnchor;

        [SerializeField]
        [Tooltip("West entrance of the Hub shell — snapped onto the boss exit for the return walk-out.")]
        private Transform hubEntranceAnchor;

        [SerializeField]
        [Tooltip("Root moved when relocating Hub after boss clear. Defaults to hubEntranceAnchor root.")]
        private Transform hubRoot;

        [SerializeField]
        [Tooltip("Hub/shell gate the player walks through into the first additive room.")]
        private RoomSeal hubExitSeal;

        [SerializeField]
        [Tooltip("Hub west entrance seal — opened when Hub relocates after boss clear.")]
        private RoomSeal hubEntranceSeal;

        [SerializeField]
        [Tooltip("Fires once when the player walks back into Hub after boss clear.")]
        private RoomEntranceTrigger hubReturnTrigger;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        [Tooltip("When false (Hub shell), BeginRun must be called explicitly. When true, starts on Start.")]
        private bool beginOnStart;

        private EncounterChain chain;
        private RoomSceneLoader loader;
        private RoomController activeRoom;
        private bool isBusy;
        private bool hubRelocatedForReturn;

        public EncounterChain Chain => this.chain;

        public RoomController ActiveRoom => this.activeRoom;

        public RoomSceneLoader Loader => this.loader;

        public bool IsRunActive { get; private set; }

        private async void Start()
        {
            Time.timeScale = 1f;
            this.SetHubReturnTriggerActive(false);

            if (this.beginOnStart)
            {
                await this.BeginRunAsync();
            }
        }

        public async System.Threading.Tasks.Task BeginRunAsync()
        {
            if (this.IsRunActive || this.chainDefinition == null)
            {
                return;
            }

            // Defensive: a prior Victory/Defeat overlay can leave the Editor stuck at timeScale 0.
            Time.timeScale = 1f;

            this.loader = new RoomSceneLoader();
            this.chain = new EncounterChain(this.chainDefinition);
            this.IsRunActive = true;
            this.hubRelocatedForReturn = false;
            this.hubExitSeal?.SetSealed(false);
            this.hubEntranceSeal?.SetSealed(true);
            this.SetHubReturnTriggerActive(false);
            await this.EnterRoomAsync(walkInFromHub: true, previous: null, alignToHubExit: true);
        }

        private async System.Threading.Tasks.Task EnterRoomAsync(
            bool walkInFromHub,
            RoomController previous,
            bool alignToHubExit)
        {
            if (this.isBusy)
            {
                return;
            }

            this.isBusy = true;
            try
            {
                var index = this.chain.Index;
                Transform alignExit = null;
                if (previous != null)
                {
                    alignExit = previous.ExitAnchor;
                }
                else if (alignToHubExit)
                {
                    alignExit = this.hubExitAnchor;
                }

                var entry = this.chain.Current;
                var room = await this.loader.EnsureLoadedAsync(index, entry.SceneName, alignExit);
                await this.EnsureAheadLoadedAsync(index);
                await this.loader.UnloadOutsideWindowAsync(index, KeepBehind, PreloadAhead);
                this.WireLoadedRoomEntrances();

                this.BindRoom(room);

                if (!walkInFromHub)
                {
                    this.PlacePlayerAtEntrance(room);
                }

                room.Activate(sealEntrance: !walkInFromHub);
                if (walkInFromHub)
                {
                    room.ArmEntranceTrigger(true);
                }

                // Auto-clear rooms open their exit during Activate; unlock the next doorway now.
                if (room.State == RoomSealState.ExitOpen)
                {
                    this.OpenNextRoomEntrance(index);
                }
            }
            finally
            {
                this.isBusy = false;
            }
        }

        private async System.Threading.Tasks.Task EnsureAheadLoadedAsync(int currentIndex)
        {
            for (var offset = 1; offset <= PreloadAhead; offset++)
            {
                var nextIndex = currentIndex + offset;
                if (nextIndex >= this.chain.Count)
                {
                    break;
                }

                if (this.loader.IsLoaded(nextIndex))
                {
                    continue;
                }

                if (!this.loader.TryGet(nextIndex - 1, out var previousRoom) || previousRoom.ExitAnchor == null)
                {
                    break;
                }

                var entry = this.chain.GetEntry(nextIndex);
                await this.loader.EnsureLoadedAsync(nextIndex, entry.SceneName, previousRoom.ExitAnchor);
            }
        }

        private void WireLoadedRoomEntrances()
        {
            foreach (var index in this.loader.LoadedIndices)
            {
                if (!this.loader.TryGet(index, out var room) || room == null)
                {
                    continue;
                }

                room.PlayerEntered -= this.OnPlayerEnteredRoom;
                room.PlayerEntered += this.OnPlayerEnteredRoom;
            }
        }

        private void BindRoom(RoomController room)
        {
            if (this.activeRoom != null)
            {
                this.activeRoom.Cleared -= this.OnRoomCleared;
            }

            this.activeRoom = room;
            this.activeRoom.Cleared += this.OnRoomCleared;
        }

        private void PlacePlayerAtEntrance(RoomController room)
        {
            if (this.playerRoot == null || room.EntranceAnchor == null)
            {
                return;
            }

            var motor = this.playerRoot.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
            if (motor != null)
            {
                motor.SetPosition(room.EntranceAnchor.position);
            }
            else
            {
                this.playerRoot.position = room.EntranceAnchor.position;
            }
        }

        private async void OnRoomCleared(RoomController room)
        {
            if (room.RoomType == RoomType.Boss)
            {
                await this.HandleBossClearedAsync(room);
                return;
            }

            // Clear opens this room's exit; also open the next room's entrance so the shared
            // doorway is not still blocked by the preloaded neighbour's sealed gate.
            this.OpenNextRoomEntrance(this.chain.Index);
        }

        private async System.Threading.Tasks.Task HandleBossClearedAsync(RoomController bossRoom)
        {
            this.chain.CompleteFromBossClear();
            this.IsRunActive = false;
            this.UnbindActiveRoom();

            var tracker = this.runEndTracker?.Tracker;
            if (tracker == null)
            {
                Debug.LogWarning("[RunController] Boss cleared but RunEndTracker is missing; loading hub directly.");
                RunSceneLoader.LoadHub();
                return;
            }

            if (!tracker.HasEnded && !tracker.PendingBossVictory)
            {
                tracker.EndRun(RunOutcome.Victory);
            }

            // Victory already recorded — Hub walk-out is presentation only.
            // Keep gameplay running so the player can walk out; summary UI may still pause if shown.
            Time.timeScale = 1f;
            this.RelocateHubOntoBossExit(bossRoom);
            this.hubExitSeal?.SetSealed(true);
            this.hubEntranceSeal?.SetSealed(false);
            this.SetHubReturnTriggerActive(true);
            await System.Threading.Tasks.Task.CompletedTask;
        }

        private void RelocateHubOntoBossExit(RoomController bossRoom)
        {
            if (this.hubRelocatedForReturn || bossRoom == null || bossRoom.ExitAnchor == null)
            {
                return;
            }

            var entrance = this.hubEntranceAnchor;
            if (entrance == null)
            {
                Debug.LogWarning("[RunController] hubEntranceAnchor missing; cannot relocate Hub after boss.", this);
                return;
            }

            var root = this.hubRoot != null ? this.hubRoot : entrance.root;
            var delta = bossRoom.ExitAnchor.position - entrance.position;
            root.position += delta;
            this.hubRelocatedForReturn = true;
        }

        private void OpenNextRoomEntrance(int currentIndex)
        {
            var nextIndex = currentIndex + 1;
            if (!this.loader.TryGet(nextIndex, out var next) || next == null)
            {
                return;
            }

            next.OpenEntrance();
        }

        private void OnPlayerEnteredRoom(RoomController room)
        {
            if (!this.IsRunActive || room == null)
            {
                return;
            }

            // Entering the already-active first room from Hub: permanently seal the shell gate.
            if (ReferenceEquals(room, this.activeRoom))
            {
                this.hubExitSeal?.SetSealed(true);
                return;
            }

            if (this.isBusy)
            {
                return;
            }

            // Only accept the next room in the chain.
            var nextIndex = this.chain.Index + 1;
            if (!this.loader.TryGet(nextIndex, out var expected) || !ReferenceEquals(expected, room))
            {
                return;
            }

            if (!this.chain.TryAdvanceAfterExit())
            {
                return;
            }

            var previous = this.activeRoom;
            this.BindRoom(room);
            // Seal entrance behind only after the player has already crossed the doorway
            // (entrance trigger sits past the door throat). Then permanently close the previous exit.
            room.Activate(sealEntrance: true);
            previous?.SealExit();

            if (room.State == RoomSealState.ExitOpen)
            {
                this.OpenNextRoomEntrance(this.chain.Index);
            }

            _ = this.RefreshWindowAsync();
        }

        private async void OnHubReturnTriggerCrossed()
        {
            if (!this.hubRelocatedForReturn)
            {
                return;
            }

            this.SetHubReturnTriggerActive(false);
            this.hubEntranceSeal?.SetSealed(true);

            if (this.loader != null)
            {
                // Drop the boss (and any leftover chain rooms) once the player is back in Hub.
                await this.loader.UnloadAllAsync();
            }
        }

        private void SetHubReturnTriggerActive(bool active)
        {
            if (this.hubReturnTrigger == null)
            {
                return;
            }

            this.hubReturnTrigger.gameObject.SetActive(active);
            this.hubReturnTrigger.SetArmed(active);
        }

        private async System.Threading.Tasks.Task RefreshWindowAsync()
        {
            if (this.isBusy)
            {
                return;
            }

            this.isBusy = true;
            try
            {
                await this.EnsureAheadLoadedAsync(this.chain.Index);
                await this.loader.UnloadOutsideWindowAsync(this.chain.Index, KeepBehind, PreloadAhead);
                this.WireLoadedRoomEntrances();
            }
            finally
            {
                this.isBusy = false;
            }
        }

        private void UnbindActiveRoom()
        {
            if (this.activeRoom == null)
            {
                return;
            }

            this.activeRoom.Cleared -= this.OnRoomCleared;
            this.activeRoom = null;
        }

        private void OnEnable()
        {
            if (this.hubReturnTrigger != null)
            {
                this.hubReturnTrigger.Crossed += this.OnHubReturnTriggerCrossed;
            }
        }

        private void OnDisable()
        {
            if (this.hubReturnTrigger != null)
            {
                this.hubReturnTrigger.Crossed -= this.OnHubReturnTriggerCrossed;
            }
        }

        private void OnDestroy()
        {
            this.UnbindActiveRoom();
            if (this.loader == null)
            {
                return;
            }

            foreach (var index in this.loader.LoadedIndices)
            {
                if (this.loader.TryGet(index, out var room) && room != null)
                {
                    room.PlayerEntered -= this.OnPlayerEnteredRoom;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            EncounterChainDefinition definition,
            Transform player,
            Transform hubExit,
            RunEndTrackerBehaviour tracker,
            bool autoBegin,
            RoomSeal hubExitRoomSeal = null,
            Transform hubEntrance = null,
            Transform relocatedHubRoot = null,
            RoomSeal hubEntranceRoomSeal = null,
            RoomEntranceTrigger returnTrigger = null)
        {
            this.chainDefinition = definition;
            this.playerRoot = player;
            this.hubExitAnchor = hubExit;
            this.hubEntranceAnchor = hubEntrance;
            this.hubRoot = relocatedHubRoot;
            this.hubExitSeal = hubExitRoomSeal;
            this.hubEntranceSeal = hubEntranceRoomSeal;
            this.hubReturnTrigger = returnTrigger;
            this.runEndTracker = tracker;
            this.beginOnStart = autoBegin;
        }
#endif
    }
}
