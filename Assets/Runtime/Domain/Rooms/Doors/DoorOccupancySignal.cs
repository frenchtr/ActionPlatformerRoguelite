using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    /// <summary>
    /// Player occupancy of a door's proximity volume crossed empty, or a lock
    /// changed while the player was still inside.
    /// </summary>
    public readonly struct DoorOccupancySignal
    {
        public Door Target { get; init; }

        public bool Occupied { get; init; }
    }
}
