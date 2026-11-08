using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run from the Hub shell: loads rooms additively into the seamless world
    /// and ends via <see cref="RunEndTracker"/> on boss clear.
    /// Keeps a sliding window of rooms loaded (3 behind, current, 3 ahead) so the next doors
    /// are already present before the player arrives.
    /// </summary>
    public class RunController : MonoBehaviour
    {
        public const int PreloadAhead = 3;
        public const int KeepBehind = 3;

        [SerializeField]
        private EncounterChainDefinition chainDefinition;

        [SerializeField]
        private Transform playerRoot;

        [SerializeField]
        private Transform hubExitAnchor;

        [SerializeField]
        [Tooltip("Hub/shell gate the player walks through into the first additive room.")]
        private RoomSeal hubExitSeal;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        [Tooltip("When false (Hub shell), BeginRun must be called explicitly. When true, starts on Start.")]
        private bool beginOnStart;

        private EncounterChain chain;
        private RoomSceneLoader loader;
        private RoomController activeRoom;
        private bool isBusy;

        public EncounterChain Chain => this.chain;

        public RoomController ActiveRoom => this.activeRoom;

        public RoomSceneLoader Loader => this.loader;

        public bool IsRunActive { get; private set; }

        private async void Start()
        {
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

            this.loader = new RoomSceneLoader();
            this.chain = new EncounterChain(this.chainDefinition);
            this.IsRunActive = true;
            // Open the shell gate so the player can walk into the first room.
            this.hubExitSeal?.SetSealed(false);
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

                this.BindRoom(room);

                // Seamless Hub: do not teleport the player into the first gap; they walk in.
                // Later rooms still snap to the entrance so additive alignment stays reliable.
                if (!walkInFromHub)
                {
                    this.PlacePlayerAtEntrance(room);
                }

                // First room keeps its entrance open for the Hub walk-in; later rooms seal behind.
                room.Activate(sealEntrance: !walkInFromHub);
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

        private void BindRoom(RoomController room)
        {
            if (this.activeRoom != null)
            {
                this.activeRoom.Cleared -= this.OnRoomCleared;
                this.activeRoom.ExitCrossed -= this.OnRoomExitCrossed;
            }

            this.activeRoom = room;
            this.activeRoom.Cleared += this.OnRoomCleared;
            this.activeRoom.ExitCrossed += this.OnRoomExitCrossed;
        }

        private void PlacePlayerAtEntrance(RoomController room)
        {
            if (this.playerRoot == null || room.EntranceAnchor == null)
            {
                return;
            }

            this.playerRoot.position = room.EntranceAnchor.position;
        }

        private void OnRoomCleared(RoomController room)
        {
            if (room.RoomType != RoomType.Boss)
            {
                return;
            }

            this.chain.CompleteFromBossClear();
            this.IsRunActive = false;
            this.UnbindActiveRoom();

            // Victory EndRun is owned by BossClearFlow after the reward draft (NotifyBossCleared
            // → CompleteBossVictory). Only fall back if that flow never armed pending victory.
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
        }

        private void OnRoomExitCrossed(RoomController room)
        {
            if (!this.chain.TryAdvanceAfterExit())
            {
                return;
            }

            _ = this.EnterRoomAsync(walkInFromHub: false, previous: room, alignToHubExit: false);
        }

        private void UnbindActiveRoom()
        {
            if (this.activeRoom == null)
            {
                return;
            }

            this.activeRoom.Cleared -= this.OnRoomCleared;
            this.activeRoom.ExitCrossed -= this.OnRoomExitCrossed;
            this.activeRoom = null;
        }

        private void OnDestroy()
        {
            this.UnbindActiveRoom();
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            EncounterChainDefinition definition,
            Transform player,
            Transform hubExit,
            RunEndTrackerBehaviour tracker,
            bool autoBegin,
            RoomSeal hubExitRoomSeal = null)
        {
            this.chainDefinition = definition;
            this.playerRoot = player;
            this.hubExitAnchor = hubExit;
            this.hubExitSeal = hubExitRoomSeal;
            this.runEndTracker = tracker;
            this.beginOnStart = autoBegin;
        }
#endif
    }
}
