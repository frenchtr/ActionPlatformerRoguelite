namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Published when the player approaches a room before fully entering it
    /// (e.g. an outer ApproachTrigger). Used for music-bed crossfades (APR-111).
    /// </summary>
    public readonly struct RoomApproachSignal
    {
        public Room Room { get; init; }

        public RoomType RoomType { get; init; }
    }
}
