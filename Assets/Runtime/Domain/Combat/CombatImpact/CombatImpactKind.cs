namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatImpact
{
    /// <summary>
    /// Feel-facing combat impacts that are not necessarily HP damage events.
    /// Landing / fall impacts are intentionally omitted for now.
    /// </summary>
    public enum CombatImpactKind
    {
        None = 0,
        TimedBlock = 1,
        ParryDeflect = 2,
    }
}
