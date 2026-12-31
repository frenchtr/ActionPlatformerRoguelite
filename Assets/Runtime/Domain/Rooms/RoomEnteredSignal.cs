namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    public readonly struct RoomEnteredSignal
    {
        public IRoomIdentity Room { get; init; }
    }
}
