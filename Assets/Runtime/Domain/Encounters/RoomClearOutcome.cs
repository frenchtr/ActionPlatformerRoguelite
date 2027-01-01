namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// What one Room clear pays out and holds back: the flat Gold purse, the clear
    /// fanfare, the exit hold, and the offering beat. Computed from
    /// <see cref="RoomClearKind"/> by <see cref="RoomClearOutcomes"/>.
    /// The default value is a plain Combat Room clear.
    /// </summary>
    public readonly struct RoomClearOutcome
    {
        public RoomClearKind Kind { get; init; }

        /// <summary>
        /// When true, the flat room-clear Gold purse pays. Combat Rooms leave this
        /// false because their enemies drop Gold on death. Event clears opt in.
        /// </summary>
        public bool GrantsFlatGold { get; init; }

        /// <summary>
        /// When true, the run-gold grant skips this clear.
        /// </summary>
        public bool SuppressGoldReward { get; init; }

        /// <summary>
        /// When true, the generic room-cleared banner and sting stay silent.
        /// Elite and Boss clears play their own victory fanfare instead.
        /// </summary>
        public bool SuppressClearFanfare { get; init; }

        /// <summary>
        /// When true, the east exit stays sealed until <see cref="ExitHoldReleasedSignal"/>.
        /// </summary>
        public bool HoldExit { get; init; }

        /// <summary>
        /// The offering beat this clear opens after its fanfare.
        /// </summary>
        public RoomClearOfferingBeat OfferingBeat { get; init; }

        public bool HasOfferingBeat => this.OfferingBeat != RoomClearOfferingBeat.None;
    }
}
