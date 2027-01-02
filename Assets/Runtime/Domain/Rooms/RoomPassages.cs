using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Rooms-owned passage queries. Other modules lock and unlock exits through
    /// <see cref="ILockable"/> without seeing Gate or LevelModule.
    /// </summary>
    public static class RoomPassages
    {
        public static IReadOnlyList<IRoomIdentity> ActiveIdentities
        {
            get
            {
                var rooms = Room.ActiveRooms;
                var identities = new IRoomIdentity[rooms.Count];
                for (var i = 0; i < rooms.Count; i++)
                {
                    identities[i] = rooms[i];
                }

                return identities;
            }
        }

        public static IRoomIdentity FindPlayerRoom()
        {
            var rooms = Room.ActiveRooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room != null && room.IsPlayerInside())
                {
                    return room;
                }
            }

            return null;
        }

        public static Room AsRoom(IRoomIdentity identity)
        {
            return identity as Room;
        }

        public static UnityEngine.SceneManagement.Scene SceneOf(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            return room != null ? room.gameObject.scene : default;
        }

        public static bool HasWestPassage(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            return room != null && room.GetWestGate() != null;
        }

        public static ILockable ExitLock(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            var passageLock = room?.GetEastGate()?.WestLockable;
            return passageLock ?? RoomDoorLock(room, "DoorEast");
        }

        public static ILockable EntranceLock(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            var passageLock = room?.GetWestGate()?.EastLockable;
            return passageLock ?? RoomDoorLock(room, "DoorWest");
        }

        public static ILockable RoomExitLock(IRoomIdentity identity)
        {
            return RoomDoorLock(AsRoom(identity), "DoorEast");
        }

        public static ILockable RoomEntranceLock(IRoomIdentity identity)
        {
            return RoomDoorLock(AsRoom(identity), "DoorWest");
        }

        /// <summary>
        /// True once the player is inside the room and east of the entrance door
        /// threshold. Rooms without an environment west door count as cleared.
        /// </summary>
        public static bool HasClearedEntranceThreshold(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            if (room == null)
            {
                return false;
            }

            var door = room.GetEnvironmentDoor("DoorWest");
            if (door == null)
            {
                return true;
            }

            var player = FindPlayerTransform();
            if (player == null)
            {
                return false;
            }

            return player.position.x >= door.transform.position.x + EntranceClearance;
        }

        private const float EntranceClearance = 1.25f;

        private static ILockable RoomDoorLock(Room room, string doorName)
        {
            var door = room != null ? room.GetEnvironmentDoor(doorName) : null;
            return Doors.EnvironmentDoorLock.Bind(door);
        }

        private static Transform FindPlayerTransform()
        {
            try
            {
                var tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null)
                {
                    return tagged.transform;
                }
            }
            catch (UnityException)
            {
                // Tag may be undefined in isolated EditMode fixtures.
            }

            return null;
        }

        public static bool TryGetEastTarget(IRoomIdentity identity, float y, float z, out Vector3 target)
        {
            target = default;
            var room = AsRoom(identity);
            var module = room != null ? room.LevelModule : null;
            var next = module != null ? module.NextCoupler : null;
            if (next == null)
            {
                return false;
            }

            target = new Vector3(next.Position.x, y, z);
            return true;
        }

        public static bool TryGetSpan(IRoomIdentity identity, out float minX, out float maxX)
        {
            minX = 0f;
            maxX = 0f;
            var room = AsRoom(identity);
            var module = room != null ? room.LevelModule : null;
            if (module == null)
            {
                return false;
            }

            var previous = module.PreviousCoupler;
            var next = module.NextCoupler;
            if (previous == null && next == null)
            {
                return false;
            }

            minX = previous != null ? previous.Position.x : next.Position.x - 8f;
            maxX = next != null ? next.Position.x : previous.Position.x + 8f;
            if (maxX < minX)
            {
                (minX, maxX) = (maxX, minX);
            }

            return maxX > minX;
        }
    }
}
