using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Rooms owner queries. Other modules ask for identity plus enter/load signals.
    /// </summary>
    public interface IRooms
    {
        IReadOnlyList<IRoomIdentity> ActiveRooms { get; }

        IRoomIdentity FindPlayerRoom();

        bool TryGetSpan(IRoomIdentity room, out float minX, out float maxX);
    }
}
