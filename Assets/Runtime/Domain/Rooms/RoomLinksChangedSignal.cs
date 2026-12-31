namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    public readonly struct RoomLinksChangedSignal
    {
        public IRoomIdentity Room { get; init; }
    }
}
