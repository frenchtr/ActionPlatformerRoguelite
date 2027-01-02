using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Locks the east exit of combat rooms until the room is cleared
    /// (<see cref="RoomClearedSignal"/>). If that door is unlocked early
    /// (the next passage airlock rearm), the seal goes back on.
    /// Talks to Rooms through <see cref="IRoomIdentity"/> and passage locks.
    /// </summary>
    public sealed class RoomExitSeal : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly HashSet<IRoomIdentity> trackedRooms = new();
        private readonly HashSet<IRoomIdentity> clearedRooms = new();
        private int clearDepth;
        private bool releaseWaiting;
        private bool wasDisposed;

        public RoomExitSeal(ISignalBus signalBus)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));

            this.signalBus.Subscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Subscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.signalBus.Subscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);
            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<ExitHoldReleasedSignal>(this.OnExitHoldReleased);
            this.signalBus.Subscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);

            var activeRooms = RoomPassages.ActiveIdentities;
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
            this.signalBus.Unsubscribe<ExitHoldReleasedSignal>(this.OnExitHoldReleased);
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
        /// Arming the next passage calls <c>RearmAirlock</c>, which unlocks this exit.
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

                var exitDoor = RoomPassages.ExitLock(room);
                var roomExit = RoomPassages.RoomExitLock(room);
                if (!ReferenceEquals(exitDoor, signal.Target)
                    && !ReferenceEquals(roomExit, signal.Target))
                {
                    continue;
                }

                this.SyncSeal(room, animate: false);
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            this.clearDepth++;
            var releaseNow = this.releaseWaiting;
            try
            {
                this.CollectAndMarkCleared(signal, signal.HoldExit && !releaseNow);
            }
            finally
            {
                this.clearDepth--;
                if (this.clearDepth == 0)
                {
                    this.releaseWaiting = false;
                }
            }
        }

        private void CollectAndMarkCleared(RoomClearedSignal signal, bool holdExit)
        {
            var matches = new List<IRoomIdentity>();
            var preferred = new List<IRoomIdentity>();

            foreach (var room in this.trackedRooms)
            {
                CollectClearCandidate(room, signal.RoomId, matches, preferred);
            }

            var activeRooms = RoomPassages.ActiveIdentities;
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
                this.MarkCleared(targets[i], holdExit);
            }
        }

        /// <summary>
        /// Elite fanfare kept the door sealed. Open it once the beat ends.
        /// A release published from inside the clear itself is remembered so the
        /// seal still opens the door when it handles that clear afterwards.
        /// </summary>
        private void OnExitHoldReleased(ExitHoldReleasedSignal signal)
        {
            _ = signal;
            var unlocked = this.UnlockHeld();
            if (this.clearDepth > 0 || unlocked == 0)
            {
                this.releaseWaiting = true;
            }
        }

        private int UnlockHeld()
        {
            var held = new List<IRoomIdentity>(this.clearedRooms.Count);
            foreach (var room in this.clearedRooms)
            {
                held.Add(room);
            }

            for (var i = 0; i < held.Count; i++)
            {
                RoomExitSeal.UnlockExit(held[i]);
            }

            return held.Count;
        }

        private static void CollectClearCandidate(
            IRoomIdentity room,
            string roomId,
            List<IRoomIdentity> matches,
            List<IRoomIdentity> preferred)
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

        private void MarkCleared(IRoomIdentity room, bool holdExit)
        {
            this.clearedRooms.Add(room);
            if (holdExit)
            {
                return;
            }

            RoomExitSeal.UnlockExit(room);
        }

        private static void UnlockExit(IRoomIdentity room)
        {
            if (room == null)
            {
                return;
            }

            RoomPassages.ExitLock(room)?.Unlock();
            RoomPassages.RoomExitLock(room)?.Unlock();
        }

        private void SyncSeal(IRoomIdentity room, bool animate)
        {
            if (room == null
                || !RoomExitClearPolicy.RequiresClear(room.RoomType)
                || this.clearedRooms.Contains(room))
            {
                return;
            }

            LockIfOpen(RoomPassages.ExitLock(room), animate);
            LockIfOpen(RoomPassages.RoomExitLock(room), animate);
        }

        private static void LockIfOpen(ILockable exitDoor, bool animate)
        {
            if (exitDoor != null && !exitDoor.IsLocked)
            {
                exitDoor.Lock(animate);
            }
        }
    }
}
