namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Lifecycle of one encounter. Endless fights stay <see cref="Armed"/>; there is no fourth phase.
    /// </summary>
    public enum EncounterSessionPhase
    {
        Dormant = 0,
        Armed = 1,
        Cleared = 2,
    }
}
