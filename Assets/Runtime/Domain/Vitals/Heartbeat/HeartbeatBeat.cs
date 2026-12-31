namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat
{
    /// <summary>
    /// One half of a lub-dub. <see cref="In"/> starts the beat. <see cref="Out"/> closes it.
    /// Rest is the silence between an Out and the next In, and has no beat of its own.
    /// </summary>
    public enum HeartbeatBeat
    {
        In = 0,
        Out = 1,
    }

    /// <summary>
    /// A beat the clock emitted while advancing. Volume is the health curve sampled at this beat.
    /// </summary>
    public readonly struct HeartbeatPulse
    {
        public HeartbeatPulse(HeartbeatBeat beat, float volume, float healthPercentage)
        {
            this.Beat = beat;
            this.Volume = volume;
            this.HealthPercentage = healthPercentage;
        }

        public HeartbeatBeat Beat { get; }

        public float Volume { get; }

        public float HealthPercentage { get; }
    }

    /// <summary>
    /// Published by <see cref="HeartbeatDriver"/> for each In and Out.
    /// Listeners own what a beat means. The clock does not play audio or touch the vignette.
    /// </summary>
    public readonly struct HeartbeatBeatSignal
    {
        public HeartbeatBeat Beat { get; init; }

        public float Volume { get; init; }

        public float HealthPercentage { get; init; }
    }
}
