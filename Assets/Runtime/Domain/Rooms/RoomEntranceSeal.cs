using System;
using System.Collections.Generic;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Locks the west gate's east door behind the player once they enter a room,
    /// so the run can only progress forward through the sequence.
    /// </summary>
    public sealed class RoomEntranceSeal : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly HashSet<Room> activeRooms = new();
        private readonly HashSet<Room> enteredRooms = new();
        private bool wasDisposed;

        public RoomEntranceSeal(ISignalBus signalBus)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));

            this.signalBus.Subscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Subscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.signalBus.Subscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);

            var rooms = Room.ActiveRooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                this.TrackRoom(rooms[i]);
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
        }

        private void OnRoomLoaded(RoomLoadedSignal signal)
        {
            this.TrackRoom(RoomPassages.AsRoom(signal.Room));
        }

        private void OnRoomUnloaded(RoomUnloadedSignal signal)
        {
            var room = RoomPassages.AsRoom(signal.Room);
            this.activeRooms.Remove(room);
            this.enteredRooms.Remove(room);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            var room = RoomPassages.AsRoom(signal.Room);
            // Ignore unlinked rooms sitting at world origin during additive preload;
            // OnRoomLinksChanged checks IsPlayerInside once snapped and linked.
            if (room == null || room.GetWestGate() == null)
            {
                return;
            }

            this.HandleRoomEntered(room, animate: true);
        }

        private void OnRoomLinksChanged(RoomLinksChangedSignal signal)
        {
            var room = RoomPassages.AsRoom(signal.Room);
            if (room == null)
            {
                return;
            }

            if (this.enteredRooms.Contains(room)
                || (room.GetWestGate() != null && room.IsPlayerInside()))
            {
                this.HandleRoomEntered(room, animate: false);
            }
        }

        private void TrackRoom(Room room)
        {
            if (room == null)
            {
                return;
            }

            this.activeRooms.Add(room);

            // Unlinked rooms may still sit at world origin while being streamed and snapped;
            // wait until RoomLinksChangedSignal fires in their final placed pose.
            if (room.GetWestGate() != null && room.IsPlayerInside())
            {
                this.HandleRoomEntered(room, animate: false);
            }
        }

        private void HandleRoomEntered(Room room, bool animate)
        {
            if (room == null)
            {
                return;
            }

            this.activeRooms.Add(room);
            this.enteredRooms.Add(room);
            this.TrySealEntrance(room, animate);
        }

        /// <summary>
        /// Seals entered rooms once the player has cleared the entrance door threshold.
        /// </summary>
        public void Tick()
        {
            if (this.enteredRooms.Count == 0)
            {
                return;
            }

            var rooms = new Room[this.enteredRooms.Count];
            this.enteredRooms.CopyTo(rooms);
            for (var i = 0; i < rooms.Length; i++)
            {
                this.TrySealEntrance(rooms[i], animate: true);
            }
        }

        private void TrySealEntrance(Room room, bool animate)
        {
            if (room == null || !RoomPassages.HasClearedEntranceThreshold(room))
            {
                return;
            }

            this.SealEntranceIfLinked(room, animate);
        }

        private void SealEntranceIfLinked(Room room, bool animate)
        {
            var westGate = room.GetWestGate();
            var entranceDoor = westGate?.EastLockable ?? RoomPassages.EntranceLock(room);
            if (entranceDoor != null && !entranceDoor.IsLocked)
            {
                entranceDoor.Lock(animate);
            }

            var roomEntrance = RoomPassages.RoomEntranceLock(room);
            if (roomEntrance != null && !roomEntrance.IsLocked)
            {
                roomEntrance.Lock(animate);
            }
        }
    }
}
