using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run: loads the linear encounter chain additively and ends via
    /// <see cref="RunEndTracker"/> on boss clear (summary UI returns to hub).
    /// </summary>
    public class RunController : MonoBehaviour
    {
        [SerializeField]
        private EncounterChainDefinition chainDefinition;

        [SerializeField]
        private Transform playerRoot;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        private EncounterChain chain;
        private RoomSceneLoader loader;
        private RoomController activeRoom;
        private bool isBusy;

        public EncounterChain Chain => this.chain;

        public RoomController ActiveRoom => this.activeRoom;

        public bool IsRunActive { get; private set; }

        private async void Start()
        {
            await this.BeginRunAsync();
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
            await this.LoadCurrentRoomAsync(previous: null);
        }

        private async System.Threading.Tasks.Task LoadCurrentRoomAsync(RoomController previous)
        {
            if (this.isBusy)
            {
                return;
            }

            this.isBusy = true;
            try
            {
                var entry = this.chain.Current;
                var room = await this.loader.LoadNextAsync(entry.SceneName, previous);
                this.BindRoom(room);
                this.PlacePlayerAtEntrance(room);
                room.Activate();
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
            RunEndTrackerBehaviour tracker)
        {
            this.chainDefinition = definition;
            this.playerRoot = player;
            this.runEndTracker = tracker;
        }
#endif
    }
}
