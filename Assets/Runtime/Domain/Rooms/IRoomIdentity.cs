using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Rooms module identity. Other modules read room id and type, and hear enter/load
    /// signals. Spatial internals stay inside Rooms.
    /// </summary>
    public interface IRoomIdentity
    {
        string RoomId { get; }

        RoomType RoomType { get; }

        /// <summary>
        /// False until the run unlocks this room (player passed the preceding passage).
        /// </summary>
        bool InhabitantsUnlocked { get; }

        /// <summary>
        /// True when a player collider is currently inside the enter trigger.
        /// </summary>
        bool IsPlayerInside();
    }
}
