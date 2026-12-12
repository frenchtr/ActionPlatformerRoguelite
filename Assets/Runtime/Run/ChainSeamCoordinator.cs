using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Arms the next gate/room seam; on cross unlocks inhabitants and notifies listeners
    /// so run orchestration can begin, advance, or enter the trailing Hub.
    /// </summary>
    public sealed class ChainSeamCoordinator
    {
        private readonly EncounterChainNavigator navigator;
        private readonly Func<ModuleStreamer> getStreamer;
        private readonly Func<bool> isBeginInProgress;
        private readonly Func<bool> isReanchorInProgress;
        private readonly Func<int> streamingEpoch;

        private Gate wiredGate;
        private RoomModule wiredRoom;

        public ChainSeamCoordinator(
            EncounterChainNavigator navigator,
            Func<ModuleStreamer> getStreamer,
            Func<bool> isBeginInProgress,
            Func<bool> isReanchorInProgress,
            Func<int> streamingEpoch = null)
        {
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            this.getStreamer = getStreamer ?? throw new ArgumentNullException(nameof(getStreamer));
            this.isBeginInProgress = isBeginInProgress ?? throw new ArgumentNullException(nameof(isBeginInProgress));
            this.isReanchorInProgress = isReanchorInProgress
                ?? throw new ArgumentNullException(nameof(isReanchorInProgress));
            this.streamingEpoch = streamingEpoch;
        }

        /// <summary>Raised after inhabitants past the Gate are unlocked.</summary>
        public Action GatePassedAfterUnlock { get; set; }

        /// <summary>Raised after the wired room unlocks inhabitants (or trailing-hub check is ready).</summary>
        public Action RoomEnteredAfterUnlock { get; set; }

        /// <summary>
        /// Raised with the chain index and module about to unlock, before inhabitants wake.
        /// </summary>
        public Action<int, LevelModule> BeforeInhabitantsUnlock { get; set; }

        public Task WireAdvanceListenerAsync()
        {
            return this.WireAdvanceListenerAsync(this.CurrentStreamingEpoch());
        }

        /// <summary>
        /// Arms the seam for <paramref name="capturedEpoch"/>. A stale caller returns
        /// without unwiring, so a run reset that already armed the next chain keeps that seam.
        /// </summary>
        public async Task WireAdvanceListenerAsync(int capturedEpoch)
        {
            if (!this.IsStreamingCurrent(capturedEpoch))
            {
                return;
            }

            this.UnwireAdvanceListener();
            var targetIndex = this.navigator.ComputeWireTargetIndex();
            if (targetIndex < 0)
            {
                return;
            }

            // Load-gate: do not arm the seam until the target (and preload window) is ready.
            var ready = await this.EnsureSeamTargetReadyAsync(targetIndex, capturedEpoch);
            if (!this.IsStreamingCurrent(capturedEpoch))
            {
                return;
            }

            if (!ready)
            {
                Debug.LogWarning(
                    $"[ChainSeamCoordinator] Seam target index {targetIndex} not ready — throat remains disarmed.");
                return;
            }

            this.navigator.SetWireTarget(targetIndex);
            var chain = this.navigator.Chain;
            var streamer = this.getStreamer();
            if (chain == null || streamer == null)
            {
                return;
            }

            var roomType = chain.GetRoomType(targetIndex);

            if (roomType == RoomType.Gate && streamer.TryGetGate(targetIndex, out var gate))
            {
                this.wiredGate = gate;
                // Subscribe before arming so SetThroatArmed catch-up (player already past throat
                // after a late Crossroads promote) still advances the chain.
                gate.PlayerPassedThroat += this.OnGatePlayerPassedThroat;
                // A gate already passed this run keeps its west door shut. Arming it for
                // the next Hub exit has to open that side again.
                gate.RearmAirlock();
                gate.SetThroatArmed(true);

                if (!gate.AirlockEngaged
                    && (gate.IsPlayerInThroat() || gate.IsPlayerPastThroat()))
                {
                    this.OnGatePlayerPassedThroat(gate);
                }

                return;
            }

            if (streamer.TryGetRoom(targetIndex, out var room))
            {
                this.wiredRoom = room;
                room.PlayerEntered += this.OnRoomPlayerEntered;

                if (room.IsPlayerInside())
                {
                    this.OnRoomPlayerEntered(room);
                }
            }
        }

        public Task<bool> EnsureSeamTargetReadyAsync(int targetIndex)
        {
            return this.EnsureSeamTargetReadyAsync(targetIndex, this.CurrentStreamingEpoch());
        }

        public async Task<bool> EnsureSeamTargetReadyAsync(int targetIndex, int capturedEpoch)
        {
            var streamer = this.getStreamer();
            var chain = this.navigator.Chain;
            if (streamer == null || chain == null || !this.IsStreamingCurrent(capturedEpoch))
            {
                return false;
            }

            if (streamer.TryGet(targetIndex, out var existing) && existing != null)
            {
                return true;
            }

            // Crossroads suspends the chosen room until PortalGate commit promotes it.
            // Portal throat advance can race that promote — wait briefly for the slot.
            if (streamer.IsChainIndexSuspended(targetIndex))
            {
                const int maxYields = 120;
                for (var i = 0; i < maxYields; i++)
                {
                    await Task.Yield();
                    if (!this.IsStreamingCurrent(capturedEpoch))
                    {
                        return false;
                    }

                    if (streamer.TryGet(targetIndex, out existing) && existing != null)
                    {
                        return true;
                    }

                    if (!streamer.IsChainIndexSuspended(targetIndex))
                    {
                        break;
                    }
                }

                if (streamer.TryGet(targetIndex, out existing) && existing != null)
                {
                    return true;
                }
            }

            LevelModule previous = null;
            if (targetIndex > 0)
            {
                streamer.TryGet(targetIndex - 1, out previous);
            }

            if (previous == null && !streamer.TryGet(this.navigator.CurrentChainIndex, out previous))
            {
                return false;
            }

            var sceneName = chain.GetSceneName(targetIndex);
            var loaded = await streamer.EnsureLoadedAsync(
                targetIndex,
                sceneName,
                previous,
                () => this.IsStreamingCurrent(capturedEpoch));
            return loaded != null && this.IsStreamingCurrent(capturedEpoch);
        }

        private int CurrentStreamingEpoch()
        {
            return this.streamingEpoch != null ? this.streamingEpoch() : 0;
        }

        private bool IsStreamingCurrent(int capturedEpoch)
        {
            return this.streamingEpoch == null || this.streamingEpoch() == capturedEpoch;
        }

        public void UnwireAdvanceListener()
        {
            if (this.wiredGate != null)
            {
                this.wiredGate.SetThroatArmed(false);
                this.wiredGate.PlayerPassedThroat -= this.OnGatePlayerPassedThroat;
                this.wiredGate = null;
            }

            if (this.wiredRoom != null)
            {
                this.wiredRoom.PlayerEntered -= this.OnRoomPlayerEntered;
                this.wiredRoom = null;
            }

            this.navigator.ClearWireTarget();
        }

        /// <summary>
        /// Unlocks dormant encounters in the module east of the Gate the player just passed.
        /// </summary>
        public void UnlockInhabitantsPastGate(Gate gate, int gateIndex)
        {
            LevelModule nextModule = null;
            if (gate != null && gate.LevelModule != null)
            {
                nextModule = gate.LevelModule.LinkedNext;
            }

            if (nextModule == null)
            {
                this.getStreamer()?.TryGet(gateIndex + 1, out nextModule);
            }

            if (nextModule == null)
            {
                return;
            }

            this.BeforeInhabitantsUnlock?.Invoke(gateIndex + 1, nextModule);

            var room = nextModule.GetComponent<RoomModule>()
                       ?? nextModule.GetComponentInChildren<RoomModule>(true);
            if (room != null)
            {
                room.UnlockInhabitants();
                return;
            }

            // Boss / content without a Room shell — wake any IDormantEncounter under the module.
            RoomDormancy.WakeEncounters(nextModule);
        }

        private void OnGatePlayerPassedThroat(Gate gate)
        {
            if (this.navigator.WiredAdvanceTargetIndex < 0
                || this.isBeginInProgress()
                || this.isReanchorInProgress())
            {
                return;
            }

            // Passing a Gate engages its one-way airlock and wakes the next module's inhabitants.
            gate?.EngageAirlock();
            this.UnlockInhabitantsPastGate(gate, this.navigator.WiredAdvanceTargetIndex);
            this.GatePassedAfterUnlock?.Invoke();
        }

        private void OnRoomPlayerEntered(RoomModule room)
        {
            if (this.navigator.WiredAdvanceTargetIndex < 0
                || room == null
                || this.isBeginInProgress()
                || this.isReanchorInProgress())
            {
                return;
            }

            var streamer = this.getStreamer();
            if (streamer != null
                && streamer.TryGetRoom(this.navigator.WiredAdvanceTargetIndex, out var targetRoom)
                && !ReferenceEquals(room, targetRoom))
            {
                return;
            }

            // Rooms wired directly (no Gate seam) still unlock on enter.
            var module = room.GetComponentInParent<LevelModule>(true)
                ?? room.LevelModule;
            this.BeforeInhabitantsUnlock?.Invoke(this.navigator.WiredAdvanceTargetIndex, module);
            room.UnlockInhabitants();

            // Gate scenes that only expose Room+Enter (no Gate throat component) still need
            // to wake the module east of the gate — same contract as PlayerPassedThroat.
            if (room.RoomType == RoomType.Gate)
            {
                this.UnlockInhabitantsPastGate(
                    room.GetComponent<Gate>() ?? room.GetComponentInChildren<Gate>(true),
                    this.navigator.WiredAdvanceTargetIndex);
            }

            this.RoomEnteredAfterUnlock?.Invoke();
        }
    }
}
