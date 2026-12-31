using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Default <see cref="IRooms"/> over live spatial shells.
    /// </summary>
    public sealed class RoomsCatalog : IRooms
    {
        public static readonly RoomsCatalog Shared = new();

        public IReadOnlyList<IRoomIdentity> ActiveRooms => RoomPassages.ActiveIdentities;

        public IRoomIdentity FindPlayerRoom()
        {
            return RoomPassages.FindPlayerRoom();
        }

        public bool TryGetSpan(IRoomIdentity room, out float minX, out float maxX)
        {
            return RoomPassages.TryGetSpan(room, out minX, out maxX);
        }
    }
}
