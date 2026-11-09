using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Orchestrates one run from the Hub shell: additive class scenes, kitbash Room↔Gate
    /// coupling, and run end via <see cref="RunEndTracker"/> on boss clear.
    /// Sliding window is current + 2 ahead (0 behind). Crossed gates lock permanently, then
    /// unload. After boss clear, Hub relocates onto the boss exit for the walk-out.
    /// </summary>
    public class RunController : MonoBehaviour
    {
        public const int PreloadAhead = 2;
        public const int KeepBehind = 0;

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

        [SerializeField]
        [Tooltip("West entrance of the Hub shell — snapped onto the boss exit for the return walk-out.")]
        private Transform hubEntranceAnchor;

        [SerializeField]
        [Tooltip("Root moved when relocating Hub after boss clear. Defaults to hubEntranceAnchor root.")]
        private Transform hubRoot;

        [SerializeField]
        [Tooltip("Optional whitebox blocker for the hub east exit when no Door/Gate is wired.")]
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
        private bool beginOnStart;

        private EncounterChain chain;
        private RoomSceneLoader loader;
        private Room activeRoom;
        private Gate forwardGate;
        private bool isBusy;
        private bool hubRelocatedForReturn;

        public EncounterChain Chain => this.chain;

        public Room ActiveRoom => this.activeRoom;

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

            this.hubEntranceSeal?.SetSealed(true);
            this.SetHubReturnTriggerActive(false);
            await this.OpenHubExitAsync();
            await this.EnterRoomAsync(alignToHub: true, previousRoom: null, previousGate: null);
        }

        public void DebugClearActiveRoom()
        {
            this.activeRoom?.ForceClear();
        }

        private System.Threading.Tasks.Task OpenHubExitAsync()
        {
            if (this.hubExitGate != null)
            {
                this.hubExitGate.ForceOpenDoors();
            }
            else if (this.hubExitDoor != null)
            {
                ForceOpenDoor(this.hubExitDoor);
            }
            else
            {
                this.hubExitSeal?.SetSealed(false);
            }

            return System.Threading.Tasks.Task.CompletedTask;
        }

        private void SealHubExitPermanently()
        {
            if (this.hubExitGate != null)
            {
                this.hubExitGate.SealPermanently();
            }
            else if (this.hubExitDoor != null)
            {
                PermanentlyLockDoor(this.hubExitDoor);
            }
            else
            {
                this.hubExitSeal?.SetSealed(true);
            }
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

                var entry = this.chain.Current;
                var roomPrefab = entry.RoomPrefab != null ? entry.RoomPrefab : this.defaultRoomPrefab;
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

                if (room.HasForwardExit)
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
                await this.HandleBossClearedAsync(room);
                return;
            }

            await this.OpenForwardGateAsync(this.chain.Index);
        }

        private async System.Threading.Tasks.Task HandleBossClearedAsync(Room bossRoom)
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

            // Victory recorded — keep gameplay live for the Hub walk-out.
            Time.timeScale = 1f;
            await this.OpenForwardGateAsync(this.chain.Index);
            this.RelocateHubOntoBossExit(bossRoom);
            this.SealHubExitPermanently();
            this.hubEntranceSeal?.SetSealed(false);
            this.SetHubReturnTriggerActive(true);
        }

        private void RelocateHubOntoBossExit(Room bossRoom)
        {
            if (this.hubRelocatedForReturn || bossRoom == null)
            {
                return;
            }

            var bossGateModule = this.forwardGate != null ? this.forwardGate.LevelModule : null;
            if (bossGateModule == null && this.loader.TryGetGate(this.chain.Index, out var gate))
            {
                bossGateModule = gate.LevelModule;
            }

            var hubModule = this.ResolveHubReturnModule();
            if (hubModule != null && bossGateModule != null)
            {
                // Snap Hub's previous (west entrance) coupler onto the boss gate's next coupler.
                LevelModuleAlign.SnapPreviousOntoNext(hubModule, bossGateModule);
                this.hubRelocatedForReturn = true;
                return;
            }

            var entrance = this.hubEntranceAnchor;
            if (entrance == null)
            {
                Debug.LogWarning("[RunController] hubEntranceAnchor missing; cannot relocate Hub after boss.", this);
                return;
            }

            var anchorPoint = bossGateModule != null && bossGateModule.NextCoupler != null
                ? bossGateModule.NextCoupler.Position
                : bossRoom.LevelModule != null && bossRoom.LevelModule.NextCoupler != null
                    ? bossRoom.LevelModule.NextCoupler.Position
                    : bossRoom.transform.position;

            var root = this.hubRoot != null ? this.hubRoot : entrance.root;
            root.position += anchorPoint - entrance.position;
            this.hubRelocatedForReturn = true;
        }

        private LevelModule ResolveHubReturnModule()
        {
            if (this.hubExitModule != null)
            {
                return this.hubExitModule;
            }

            if (this.hubRoot != null)
            {
                return this.hubRoot.GetComponent<LevelModule>()
                       ?? this.hubRoot.GetComponentInChildren<LevelModule>(true);
            }

            if (this.hubEntranceAnchor != null)
            {
                return this.hubEntranceAnchor.GetComponentInParent<LevelModule>();
            }

            return null;
        }

        private System.Threading.Tasks.Task OpenForwardGateAsync(int roomIndex)
        {
            if (!this.loader.TryGetGate(roomIndex, out var gate) || gate == null)
            {
                return System.Threading.Tasks.Task.CompletedTask;
            }

            gate.ForceOpenDoors();
            gate.SetThroatArmed(true);
            this.forwardGate = gate;
            return System.Threading.Tasks.Task.CompletedTask;
        }

        private async void OnGateThroatPassed(Gate gate)
        {
            if (this.isBusy || gate == null)
            {
                return;
            }

            // Boss walk-out: throat only matters after Hub has relocated.
            if (!this.IsRunActive)
            {
                if (this.hubRelocatedForReturn)
                {
                    gate.SetThroatArmed(false);
                    gate.SealPermanently();
                }

                return;
            }

            var expectedIndex = this.chain.Index;
            if (!this.loader.TryGetGate(expectedIndex, out var expected) || !ReferenceEquals(expected, gate))
            {
                return;
            }

            gate.SetThroatArmed(false);
            // Permanent rear lock — never return crossed gates to proximity.
            gate.SealPermanently();

            if (!this.chain.TryAdvanceAfterExit())
            {
                await this.loader.UnloadOutsideWindowAsync(this.chain.Index, KeepBehind, PreloadAhead);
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

            // First room: permanently seal the hub exit behind the player.
            if (ReferenceEquals(room, this.activeRoom) && this.chain.Index == 0)
            {
                this.SealHubExitPermanently();
            }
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

        private static void PermanentlyLockDoor(Door door)
        {
            if (door == null)
            {
                return;
            }

            var proximity = door.GetComponent<DoorProximityController>();
            proximity?.Suspend();
            door.Lock();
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
            if (this.forwardGate != null)
            {
                this.forwardGate.PlayerPassedThroat -= this.OnGateThroatPassed;
            }
        }
    }
}
