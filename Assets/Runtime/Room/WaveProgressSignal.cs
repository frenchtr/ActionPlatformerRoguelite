namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Published when a horde or elite fight's remaining-wave readout changes.
    /// <see cref="Show"/> is false for endless fights, a cleared fight, and a host that disables.
    /// A hide keeps <see cref="RoomId"/> so a late hide cannot clear a different room.
    /// </summary>
    public readonly struct WaveProgressSignal
    {
        public string RoomId { get; init; }

        public int Remaining { get; init; }

        public int Total { get; init; }

        public bool Show { get; init; }
    }
}
