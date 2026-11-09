using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run from the Hub shell: additive class scenes, kitbash Room↔Gate coupling,
    /// and run end via <see cref="RunEndTracker"/> on boss clear.
    /// </summary>
    public class RunController : MonoBehaviour
    {
        public const int PreloadAhead = 3;
        public const int KeepBehind = 3;

        [Header("Chain")]
        [SerializeField]
        private EncounterChainDefinition chainDefinition;

        [SerializeField]
        private GameObject defaultRoomPrefab;

        [SerializeField]
        private string gateSceneName = "Gate";

        [SerializeField]
        private GameObject gatePrefab;

        [Header("Shell")]
        [SerializeField]
        private Transform hubExitAnchor;

        [SerializeField]
        private Door hubExitDoor;

        [SerializeField]
        private Gate hubExitGate;

        [SerializeField]
        private LevelModule hubExitModule;

        [Tooltip("Respawn / west opening — enabled (sealed) when the run begins.")]
        [SerializeField]
        private GameObject hubEntranceSeal;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private bool beginOnStart;

        private EncounterChain chain;
        private RoomSceneLoader loader;
        private Room activeRoom;
        private Gate forwardGate;
        private bool isBusy;

        public EncounterChain Chain => this.chain;

        public Room ActiveRoom => this.activeRoom;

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

            // Seal the west respawn opening; open the east exit into the chain.
            if (this.hubEntranceSeal != null)
            {
                this.hubEntranceSeal.SetActive(true);
            }

            await this.OpenHubExitAsync();
            await this.EnterRoomAsync(alignToHub: true, previousRoom: null, previousGate: null);
        }

        private System.Threading.Tasks.Task OpenHubExitAsync()
        {
            if (this.hubExitGate != null)
            {
                this.hubExitGate.ForceOpenDoors();
            }
            else
            {
                ForceOpenDoor(this.hubExitDoor);
            }

            return System.Threading.Tasks.Task.CompletedTask;
        }

        public void DebugClearActiveRoom()
        {
            this.activeRoom?.ForceClear();
        }

        private async System.Threading.Tasks.Task EnterRoomAsync(
            bool alignToHub,
            Room previousRoom,
            Gate previousGate)
        {
            if (this.isBusy)
            {
                return;
            }

            this.isBusy = true;
            try
            {
                var index = this.chain.Index;
                var entry = this.chain.Current;
                var roomPrefab = entry.RoomPrefab != null ? entry.RoomPrefab : this.defaultRoomPrefab;

                LevelModule alignModule = null;
                if (previousGate != null)
                {
                    alignModule = previousGate.LevelModule;
                }
                else if (previousRoom != null)
                {
                    alignModule = previousRoom.LevelModule;
                }
                else if (alignToHub)
                {
                    alignModule = this.hubExitModule;
                }

                var room = await this.loader.EnsureRoomLoadedAsync(
                    index,
                    entry.SceneName,
                    roomPrefab,
                    entry.RoomType,
                    alignModule);

                if (alignToHub && alignModule == null && this.hubExitAnchor != null && room.LevelModule != null)
                {
                    LevelModuleAlign.SnapPreviousOntoWorldPoint(
                        room.LevelModule,
                        this.hubExitAnchor.position);
                }

                this.BindRoom(room);

                // Load the forward gate BEFORE activate so auto-clear (Gap/Shop) can open it.
                if (room.HasForwardExit)
                {
                    await this.EnsureForwardGateAsync(index, room);
                }

                room.Activate();

                await this.EnsureAheadLoadedAsync(index);
                await this.loader.UnloadOutsideWindowAsync(index, KeepBehind, PreloadAhead);

                if (room.IsCleared)
                {
                    await this.OpenForwardGateAsync(index);
                }
            }
            finally
            {
                this.isBusy = false;
            }
        }

        private async System.Threading.Tasks.Task EnsureForwardGateAsync(int roomIndex, Room room)
        {
            var gate = await this.loader.EnsureGateLoadedAsync(
                roomIndex,
                this.gateSceneName,
                this.gatePrefab,
                room.LevelModule);

            gate.PlayerPassedThroat -= this.OnGateThroatPassed;
            gate.PlayerPassedThroat += this.OnGateThroatPassed;
            gate.SetThroatArmed(false);
            // Sealed until the owning room clears.
            gate.LockDoors();
            this.forwardGate = gate;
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

                if (this.loader.IsRoomLoaded(nextIndex))
                {
                    continue;
                }

                LevelModule alignFrom = null;
                var prevRoomIndex = nextIndex - 1;
                if (this.loader.TryGetGate(prevRoomIndex, out var gate) && gate.LevelModule != null)
                {
                    alignFrom = gate.LevelModule;
                }
                else if (this.loader.TryGetRoom(prevRoomIndex, out var prevRoom))
                {
                    if (prevRoom.HasForwardExit && !this.loader.IsGateLoaded(prevRoomIndex))
                    {
                        await this.EnsureForwardGateAsync(prevRoomIndex, prevRoom);
                        if (this.loader.TryGetGate(prevRoomIndex, out gate))
                        {
                            alignFrom = gate.LevelModule;
                        }
                    }
                    else
                    {
                        alignFrom = prevRoom.LevelModule;
                    }
                }

                var entry = this.chain.GetEntry(nextIndex);
                var roomPrefab = entry.RoomPrefab != null ? entry.RoomPrefab : this.defaultRoomPrefab;
                var room = await this.loader.EnsureRoomLoadedAsync(
                    nextIndex,
                    entry.SceneName,
                    roomPrefab,
                    entry.RoomType,
                    alignFrom);

                room.PlayerEntered -= this.OnPlayerEnteredRoom;
                room.PlayerEntered += this.OnPlayerEnteredRoom;

                if (room.HasForwardExit && nextIndex + 1 < this.chain.Count)
                {
                    await this.EnsureForwardGateAsync(nextIndex, room);
                }
            }
        }

        private void BindRoom(Room room)
        {
            if (this.activeRoom != null)
            {
                this.activeRoom.Cleared -= this.OnRoomCleared;
                this.activeRoom.PlayerEntered -= this.OnPlayerEnteredRoom;
            }

            this.activeRoom = room;
            this.activeRoom.Cleared += this.OnRoomCleared;
            this.activeRoom.PlayerEntered += this.OnPlayerEnteredRoom;
        }

        private async void OnRoomCleared(Room room)
        {
            if (!this.IsRunActive || room == null)
            {
                return;
            }

            if (room.RoomType == RoomType.Boss)
            {
                this.HandleBossCleared();
                return;
            }

            await this.OpenForwardGateAsync(this.chain.Index);
        }

        private void HandleBossCleared()
        {
            try
            {
                this.chain.CompleteFromBossClear();
            }
            catch (InvalidOperationException ex)
            {
                Debug.LogError($"[RunController] {ex.Message}", this);
                return;
            }

            this.IsRunActive = false;
            this.UnbindActiveRoom();

            var tracker = this.runEndTracker?.Tracker;
            if (tracker == null)
            {
                Debug.LogWarning("[RunController] Boss cleared but RunEndTracker is missing; loading hub.", this);
                RunSceneLoader.LoadHub();
                return;
            }

            if (!tracker.HasEnded && !tracker.PendingBossVictory)
            {
                tracker.NotifyBossCleared();
                tracker.CompleteBossVictory();
            }
        }

        private System.Threading.Tasks.Task OpenForwardGateAsync(int roomIndex)
        {
            if (!this.loader.TryGetGate(roomIndex, out var gate) || gate == null)
            {
                return System.Threading.Tasks.Task.CompletedTask;
            }

            // Room clear: hold open; proximity takes over again after the player passes the throat.
            gate.ForceOpenDoors();
            gate.SetThroatArmed(true);
            this.forwardGate = gate;
            return System.Threading.Tasks.Task.CompletedTask;
        }

        private async void OnGateThroatPassed(Gate gate)
        {
            if (!this.IsRunActive || this.isBusy || gate == null)
            {
                return;
            }

            var expectedIndex = this.chain.Index;
            if (!this.loader.TryGetGate(expectedIndex, out var expected) || !ReferenceEquals(expected, gate))
            {
                return;
            }

            gate.SetThroatArmed(false);
            // Do not slam both doors — return each door to its own proximity trigger.
            gate.ReleaseDoorsToProximity();

            if (!this.chain.TryAdvanceAfterExit())
            {
                return;
            }

            var previous = this.activeRoom;

            if (!this.loader.TryGetRoom(this.chain.Index, out var nextRoom) || nextRoom == null)
            {
                await this.EnterRoomAsync(alignToHub: false, previousRoom: previous, previousGate: gate);
                return;
            }

            this.BindRoom(nextRoom);

            if (nextRoom.HasForwardExit)
            {
                await this.EnsureForwardGateAsync(this.chain.Index, nextRoom);
            }

            if (!nextRoom.IsActivated)
            {
                nextRoom.Activate();
            }

            if (nextRoom.IsCleared)
            {
                await this.OpenForwardGateAsync(this.chain.Index);
            }

            await this.EnsureAheadLoadedAsync(this.chain.Index);
            await this.loader.UnloadOutsideWindowAsync(this.chain.Index, KeepBehind, PreloadAhead);
        }

        private void OnPlayerEnteredRoom(Room room)
        {
            if (!this.IsRunActive || room == null)
            {
                return;
            }

            // First room: hub exit returns to proximity so doors can close behind the player.
            if (!ReferenceEquals(room, this.activeRoom) || this.chain.Index != 0)
            {
                return;
            }

            if (this.hubExitGate != null)
            {
                this.hubExitGate.ReleaseDoorsToProximity();
            }
            else
            {
                ReleaseDoorToProximity(this.hubExitDoor);
            }
        }

        private static void ForceOpenDoor(Door door)
        {
            if (door == null)
            {
                return;
            }

            var proximity = door.GetComponent<DoorProximityController>();
            proximity?.Suspend();
            door.Unlock();
            _ = door.Open();
        }

        private static void ReleaseDoorToProximity(Door door)
        {
            if (door == null)
            {
                return;
            }

            var proximity = door.GetComponent<DoorProximityController>();
            if (proximity != null)
            {
                proximity.Resume();
                return;
            }

            _ = door.Close();
        }

        private void UnbindActiveRoom()
        {
            if (this.activeRoom == null)
            {
                return;
            }

            this.activeRoom.Cleared -= this.OnRoomCleared;
            this.activeRoom.PlayerEntered -= this.OnPlayerEnteredRoom;
            this.activeRoom = null;
        }

        private void OnDestroy()
        {
            this.UnbindActiveRoom();
            if (this.forwardGate != null)
            {
                this.forwardGate.PlayerPassedThroat -= this.OnGateThroatPassed;
            }
        }
    }
}
