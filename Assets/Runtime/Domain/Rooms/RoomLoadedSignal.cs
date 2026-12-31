namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    public readonly struct RoomLoadedSignal
    {
        public IRoomIdentity Room { get; init; }
    }
}
