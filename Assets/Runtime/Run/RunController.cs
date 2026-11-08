using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run from the Hub shell: loads rooms additively into the seamless world
    /// and ends via <see cref="RunEndTracker"/> on boss clear.
    /// </summary>
    public class RunController : MonoBehaviour
    {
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
            await this.LoadCurrentRoomAsync(previous: null, alignToHubExit: true);
        }

        private async System.Threading.Tasks.Task LoadCurrentRoomAsync(
            RoomController previous,
            bool alignToHubExit = false)
        {
            if (this.isBusy)
            {
                return;
            }

            this.isBusy = true;
            try
            {
                var entry = this.chain.Current;
                Transform alignExit = null;
                if (previous != null)
                {
                    alignExit = previous.ExitAnchor;
                }
                else if (alignToHubExit)
                {
                    alignExit = this.hubExitAnchor;
                }

                var room = await this.loader.LoadNextAsync(entry.SceneName, alignExit);
                this.BindRoom(room);

                // Seamless Hub: do not teleport the player into the first gap; they walk in.
                // Later rooms still snap to the entrance so additive alignment stays reliable.
                var walkInFromHub = previous == null;
                if (!walkInFromHub)
                {
                    this.PlacePlayerAtEntrance(room);
                }

                // First room keeps its entrance open for the Hub walk-in; later rooms seal behind.
                room.Activate(sealEntrance: !walkInFromHub);
                await this.loader.UnloadRoomsBehindAsync(keepTrailing: 1);
            }
            finally
            {
                this.isBusy = false;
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

            if (this.runEndTracker?.Tracker != null)
            {
                this.runEndTracker.Tracker.EndRun(RunOutcome.Victory);
            }
            else
            {
                Debug.LogWarning("[RunController] Boss cleared but RunEndTracker is missing; loading hub directly.");
                RunSceneLoader.LoadHub();
            }
        }

        private void OnRoomExitCrossed(RoomController room)
        {
            if (!this.chain.TryAdvanceAfterExit())
            {
                return;
            }

            _ = this.LoadCurrentRoomAsync(previous: room);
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
