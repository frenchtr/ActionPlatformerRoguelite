namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    public readonly struct RoomClearedSignal
    {
        public string RoomId { get; init; }

        /// <summary>
        /// When true, the flat room-clear purse pays. Combat rooms leave this false;
        /// their enemies drop gold on death. Event clears opt in.
        /// </summary>
        public bool GrantFlatGold { get; init; }

        /// <summary>
        /// When true, run-gold grant skips this clear (non-combat publishers).
        /// Kitbash Shop never publishes a clear; set this if a beat later does.
        /// </summary>
        public bool SuppressGoldReward { get; init; }

        /// <summary>
        /// When true, the room-cleared banner and sting stay silent.
        /// Boss death plays its own Timeline instead of the generic clear fanfare.
        /// </summary>
        public bool SuppressClearFanfare { get; init; }

        /// <summary>
        /// When true, the east exit stays sealed until <see cref="ExitHoldReleasedSignal"/>.
        /// Elite victory keeps the next room from arming while the fanfare is still playing.
        /// </summary>
        public bool HoldExit { get; init; }

        /// <summary>
        /// The clear outcome facts decided by <see cref="RoomClearOutcomes"/> from who cleared
        /// the Room. The boolean flags mirror these facts while existing subscribers move over.
        /// </summary>
        public RoomClearOutcome Outcome { get; init; }
    }

    /// <summary>
    /// The held east exit may open. Published when an elite victory beat ends.
    /// </summary>
    public readonly struct ExitHoldReleasedSignal
    {
    }
}
