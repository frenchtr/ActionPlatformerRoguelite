namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    public readonly struct RoomClearedSignal
    {
        public string RoomId { get; init; }

        /// <summary>
        /// When true, run-gold grant skips this clear (shop / gap auto-clears).
        /// APR-20 room controller should set this for non-combat beats.
        /// </summary>
        public bool SuppressGoldReward { get; init; }
    }
}
