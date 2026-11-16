namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    public readonly struct RoomClearedSignal
    {
        public string RoomId { get; init; }

        /// <summary>
        /// When true, run-gold grant skips this clear (non-combat publishers).
        /// Kitbash Shop never publishes a clear; set this if a beat later does.
        /// </summary>
        public bool SuppressGoldReward { get; init; }
    }
}
