namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    public readonly struct RoomUnloadedSignal
    {
        public IRoomIdentity Room { get; init; }
    }
}
