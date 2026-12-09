namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Encounter content that stays dormant after additive load until the run wakes it —
    /// typically when the player passes the preceding <see cref="Gates.Gate"/>.
    /// </summary>
    public interface IDormantEncounter
    {
        bool IsDormant { get; }

        /// <summary>
        /// Ends dormancy. Idempotent.
        /// Wave hosts may still keep spawned AI idle until the player enters the room.
        /// </summary>
        void Wake();
    }
}
