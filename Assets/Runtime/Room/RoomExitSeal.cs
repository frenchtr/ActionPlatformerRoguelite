using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Locks the east exit door of combat rooms until the room is cleared
    /// (<see cref="RoomClearedSignal"/>). If that door is unlocked early
    /// (the next gate's airlock rearm), the seal goes back on.
    /// </summary>
    public sealed class RoomExitSeal : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly HashSet<RoomShell> trackedRooms = new();
        private readonly HashSet<RoomShell> clearedRooms = new();
        private bool wasDisposed;

        public RoomExitSeal(ISignalBus signalBus)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));

            this.signalBus.Subscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Subscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.signalBus.Subscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);
            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);

            var activeRooms = RoomShell.ActiveRooms;
            for (var i = 0; i < activeRooms.Count; i++)
            {
                var room = activeRooms[i];
                if (room == null)
                {
                    continue;
                }

                this.trackedRooms.Add(room);
                this.SyncSeal(room, animate: false);
            }
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Unsubscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Unsubscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.signalBus.Unsubscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Unsubscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
        }

        private void OnRoomLoaded(RoomLoadedSignal signal)
        {
            if (signal.Room == null)
            {
                return;
            }

            this.trackedRooms.Add(signal.Room);
            this.SyncSeal(signal.Room, animate: false);
        }

        private void OnRoomUnloaded(RoomUnloadedSignal signal)
        {
            if (signal.Room == null)
            {
                return;
            }

            this.trackedRooms.Remove(signal.Room);
            this.clearedRooms.Remove(signal.Room);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            if (signal.Room == null)
            {
                return;
            }

            this.trackedRooms.Add(signal.Room);
            this.SyncSeal(signal.Room, animate: true);
        }

        private void OnRoomLinksChanged(RoomLinksChangedSignal signal)
        {
            if (signal.Room == null)
            {
                return;
            }

            this.trackedRooms.Add(signal.Room);
            this.SyncSeal(signal.Room, animate: false);
        }

        /// <summary>
        /// Arming the next gate calls <c>RearmAirlock</c>, which unlocks this exit.
        /// Put the seal back unless the room is already cleared.
        /// </summary>
        private void OnDoorUnlocked(DoorUnlockedSignal signal)
        {
            if (signal.Target == null)
            {
                return;
            }

            foreach (var room in this.trackedRooms)
            {
                if (room == null)
                {
                    continue;
                }

                var exitDoor = room.GetEastGate()?.WestLockable;
                if (!ReferenceEquals(exitDoor, signal.Target))
                {
                    continue;
                }

                this.SyncSeal(room, animate: false);
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            var matches = new List<RoomShell>();
            var preferred = new List<RoomShell>();

            foreach (var room in this.trackedRooms)
            {
                CollectClearCandidate(room, signal.RoomId, matches, preferred);
            }

            var activeRooms = RoomShell.ActiveRooms;
            for (var i = 0; i < activeRooms.Count; i++)
            {
                var room = activeRooms[i];
                if (!this.trackedRooms.Contains(room))
                {
                    CollectClearCandidate(room, signal.RoomId, matches, preferred);
                }
            }

            var targets = preferred.Count > 0 ? preferred : matches;
            for (var i = 0; i < targets.Count; i++)
            {
                this.MarkClearedAndUnlock(targets[i]);
            }
        }

        private static void CollectClearCandidate(
            RoomShell room,
            string roomId,
            List<RoomShell> matches,
            List<RoomShell> preferred)
        {
            if (room == null
                || !RoomExitClearPolicy.RequiresClear(room.RoomType)
                || !string.Equals(room.RoomId, roomId, StringComparison.Ordinal))
            {
                return;
            }

            matches.Add(room);
            if (room.InhabitantsUnlocked)
            {
                preferred.Add(room);
            }
        }

        private void MarkClearedAndUnlock(RoomShell room)
        {
            this.clearedRooms.Add(room);
            room.GetEastGate()?.WestLockable?.Unlock();
        }

        private void SyncSeal(RoomShell room, bool animate)
        {
            if (room == null
                || !RoomExitClearPolicy.RequiresClear(room.RoomType)
                || this.clearedRooms.Contains(room))
            {
                return;
            }

            var eastGate = room.GetEastGate();
            var exitDoor = eastGate?.WestLockable;
            if (exitDoor != null && !exitDoor.IsLocked)
            {
                exitDoor.Lock(animate);
            }
        }
    }
}
