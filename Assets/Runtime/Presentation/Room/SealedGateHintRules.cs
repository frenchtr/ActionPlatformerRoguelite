using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.SealedGateHint;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.SealedGateHint;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Room
{
    /// <summary>
    /// Shows the sealed-gate hint while the player stands in the proximity volume
    /// of an uncleared room's locked east exit. The exit is the west door of the
    /// gate linked east of that room.
    /// </summary>
    public sealed class SealedGateHintRules : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly HashSet<Door> occupiedDoors = new(RefComparer<Door>.Instance);
        private readonly HashSet<RoomShell> clearedRooms = new(RefComparer<RoomShell>.Instance);
        private readonly Dictionary<Door, bool> published = new(RefComparer<Door>.Instance);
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
            if (signal.Target is Door door)
            {
                this.Refresh(door);
            }
        }

        private void OnDoorUnlocked(DoorUnlockedSignal signal)
        {
            if (signal.Target is Door door)
            {
                this.Refresh(door);
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            this.MarkCleared(RoomShell.ActiveRooms, signal.RoomId);
            this.MarkCleared(
                UnityEngine.Object.FindObjectsByType<RoomShell>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                signal.RoomId);
            this.RefreshOccupied();
        }

        private void MarkCleared(IReadOnlyList<RoomShell> rooms, string roomId)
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

            var doors = new Door[this.occupiedDoors.Count];
            this.occupiedDoors.CopyTo(doors);
            for (var i = 0; i < doors.Length; i++)
            {
                this.Refresh(doors[i]);
            }
        }

        private void Refresh(Door door)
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

        private void HideDestroyed(Door door)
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

        private bool ShouldShow(Door door)
        {
            if (door == null || !this.occupiedDoors.Contains(door) || !door.IsLocked)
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

        private static RoomShell FindOwningRoom(Door door)
        {
            var listed = MatchOwner(RoomShell.ActiveRooms, door);
            if (listed != null)
            {
                return listed;
            }

            // EditMode fixtures and a stale active-room list can miss a live room.
            // The east-gate link is on the room component either way.
            return MatchOwner(
                UnityEngine.Object.FindObjectsByType<RoomShell>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                door);
        }

        private static RoomShell MatchOwner(IReadOnlyList<RoomShell> rooms, Door door)
        {
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room == null)
                {
                    continue;
                }

                if (ReferenceEquals(room.GetEastGate()?.WestLockable, door))
                {
                    return room;
                }
            }

            return null;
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
