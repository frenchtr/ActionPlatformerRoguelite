using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.Signals;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Shows the sealed-gate hint while the player stands in the proximity volume
    /// of an uncleared room's locked east exit. The exit is the west door of the
    /// gate linked east of that room.
    /// </summary>
    public sealed class SealedGateHintRules : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly HashSet<Component> occupiedDoors = new(RefComparer<Component>.Instance);
        private readonly HashSet<IRoomIdentity> clearedRooms = new(RefComparer<IRoomIdentity>.Instance);
        private readonly Dictionary<Component, bool> published = new(RefComparer<Component>.Instance);
        private bool wasDisposed;

        public SealedGateHintRules(ISignalBus signalBus)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));

            this.signalBus.Subscribe<DoorOccupancySignal>(this.OnDoorOccupancy);
            this.signalBus.Subscribe<DoorLockedSignal>(this.OnDoorLocked);
            this.signalBus.Subscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Subscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Subscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<DoorOccupancySignal>(this.OnDoorOccupancy);
            this.signalBus.Unsubscribe<DoorLockedSignal>(this.OnDoorLocked);
            this.signalBus.Unsubscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Unsubscribe<RoomLoadedSignal>(this.OnRoomLoaded);
            this.signalBus.Unsubscribe<RoomUnloadedSignal>(this.OnRoomUnloaded);
            this.signalBus.Unsubscribe<RoomLinksChangedSignal>(this.OnRoomLinksChanged);
        }

        private void OnDoorOccupancy(DoorOccupancySignal signal)
        {
            var door = signal.Target;
            if (door == null)
            {
                return;
            }

            if (signal.Occupied)
            {
                this.occupiedDoors.Add(door);
            }
            else
            {
                this.occupiedDoors.Remove(door);
            }

            this.Refresh(door);
        }

        private void OnDoorLocked(DoorLockedSignal signal)
        {
            this.Refresh(signal.Target as Component);
        }

        private void OnDoorUnlocked(DoorUnlockedSignal signal)
        {
            this.Refresh(signal.Target as Component);
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            this.MarkCleared(RoomPassages.ActiveIdentities, signal.RoomId);
            this.MarkCleared(
                UnityEngine.Object.FindObjectsByType<RoomModule>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                signal.RoomId);
            this.RefreshOccupied();
        }

        private void MarkCleared(IReadOnlyList<IRoomIdentity> rooms, string roomId)
        {
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room != null
                    && string.Equals(room.RoomId, roomId, StringComparison.Ordinal))
                {
                    this.clearedRooms.Add(room);
                }
            }
        }

        private void MarkCleared(RoomModule[] rooms, string roomId)
        {
            for (var i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (room != null
                    && string.Equals(room.RoomId, roomId, StringComparison.Ordinal))
                {
                    this.clearedRooms.Add(room);
                }
            }
        }

        private void OnRoomLoaded(RoomLoadedSignal signal)
        {
            _ = signal;
            this.RefreshOccupied();
        }

        private void OnRoomUnloaded(RoomUnloadedSignal signal)
        {
            if (signal.Room != null)
            {
                this.clearedRooms.Remove(signal.Room);
            }

            this.RefreshOccupied();
        }

        private void OnRoomLinksChanged(RoomLinksChangedSignal signal)
        {
            _ = signal;
            this.RefreshOccupied();
        }

        private void RefreshOccupied()
        {
            if (this.occupiedDoors.Count == 0)
            {
                return;
            }

            var doors = new Component[this.occupiedDoors.Count];
            this.occupiedDoors.CopyTo(doors);
            for (var i = 0; i < doors.Length; i++)
            {
                this.Refresh(doors[i]);
            }
        }

        private void Refresh(Component door)
        {
            if (door == null)
            {
                if (!ReferenceEquals(door, null))
                {
                    this.HideDestroyed(door);
                }

                return;
            }

            var visible = this.ShouldShow(door);
            this.published.TryGetValue(door, out var was);
            if (was == visible)
            {
                return;
            }

            if (visible)
            {
                this.published[door] = true;
            }
            else
            {
                this.published.Remove(door);
            }

            this.signalBus.Publish(new SealedGateHintSignal
            {
                Source = door,
                Visible = visible,
            });
        }

        private void HideDestroyed(Component door)
        {
            this.occupiedDoors.Remove(door);
            this.published.TryGetValue(door, out var wasShown);
            if (!wasShown)
            {
                return;
            }

            this.published.Remove(door);
            this.signalBus.Publish(new SealedGateHintSignal
            {
                Source = door,
                Visible = false,
            });
        }

        private bool ShouldShow(Component door)
        {
            if (door == null || !this.occupiedDoors.Contains(door) || !IsLocked(door))
            {
                return false;
            }

            var room = SealedGateHintRules.FindOwningRoom(door);
            if (room == null || !RoomExitClearPolicy.RequiresClear(room.RoomType))
            {
                return false;
            }

            return !this.clearedRooms.Contains(room);
        }

        private static bool IsLocked(Component door)
        {
            if (door is Door legacy)
            {
                return legacy.IsLocked;
            }

            if (door is EnvironmentDoorLock environmentLock)
            {
                return environmentLock.IsLocked;
            }

            var trigger = door.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.OpenOnTriggerBehaviour>();
            return trigger != null && trigger.IsLocked;
        }

        private static IRoomIdentity FindOwningRoom(Component door)
        {
            var listed = MatchOwner(RoomPassages.ActiveIdentities, door);
            if (listed != null)
            {
                return listed;
            }

            // EditMode fixtures and a stale active-room list can miss a live room.
            // The east passage lock is on the room identity either way.
            var found = UnityEngine.Object.FindObjectsByType<RoomModule>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < found.Length; i++)
            {
                var room = found[i];
                if (room != null && OwnsExit(room, door))
                {
                    return room;
                }
            }

            return null;
        }

        private static IRoomIdentity MatchOwner(IReadOnlyList<IRoomIdentity> rooms, Component door)
        {
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room == null)
                {
                    continue;
                }

                if (OwnsExit(room, door))
                {
                    return room;
                }
            }

            return null;
        }

        private static bool OwnsExit(IRoomIdentity room, Component door)
        {
            if (door == null)
            {
                return false;
            }

            if (MatchesLock(RoomPassages.ExitLock(room), door)
                || MatchesLock(RoomPassages.RoomExitLock(room), door))
            {
                return true;
            }

            return false;
        }

        private static bool MatchesLock(ILockable lockable, Component door)
        {
            if (lockable == null || door == null)
            {
                return false;
            }

            if (ReferenceEquals(lockable, door))
            {
                return true;
            }

            return lockable is Component component && component.gameObject == door.gameObject;
        }

        /// <summary>
        /// UnityEngine.Object equality treats destroyed instances as equal.
        /// These sets key off the component reference instead.
        /// </summary>
        private sealed class RefComparer<T> : IEqualityComparer<T>
            where T : class
        {
            public static readonly RefComparer<T> Instance = new();

            public bool Equals(T x, T y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(T obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
