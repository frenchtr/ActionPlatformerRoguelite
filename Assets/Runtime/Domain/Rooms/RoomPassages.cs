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
            return room?.GetEastGate()?.WestLockable;
        }

        public static ILockable EntranceLock(IRoomIdentity identity)
        {
            var room = AsRoom(identity);
            return room?.GetWestGate()?.EastLockable;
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
