namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Shared room identity for spatial shells (<see cref="Room"/>) and encounter systems
    /// that need a stable <see cref="RoomId"/> (waves, elite clear, shop ledger, gold grants).
    /// </summary>
    public interface IRoomIdentity
    {
        string RoomId { get; }

        RoomType RoomType { get; }
    }
}
