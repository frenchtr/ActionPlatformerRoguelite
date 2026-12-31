namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Published when a horde or elite fight's wave readout changes, including the teaching room.
    /// <see cref="Completed"/> is waves already cleared. <see cref="Show"/> is false for endless
    /// fights and when the host disables. A hide keeps <see cref="RoomId"/> so a late hide
    /// cannot clear a different room.
    /// </summary>
    public readonly struct WaveProgressSignal
    {
        public string RoomId { get; init; }

        public int Completed { get; init; }

        public int Total { get; init; }

        public bool Show { get; init; }
    }
}
