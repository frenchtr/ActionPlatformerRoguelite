namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Who cleared a Room. <see cref="RoomClearOutcomes"/> turns this into one
    /// <see cref="RoomClearOutcome"/>.
    /// </summary>
    public enum RoomClearKind
    {
        CombatRoom = 0,
        Elite = 1,
        Boss = 2,
        Event = 3,
    }
}
