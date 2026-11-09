namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    public sealed class RoomClearedSignal
    {
        public Room Room { get; init; }

        public RoomType RoomType { get; init; }

        public string RoomId { get; init; }
    }
}
