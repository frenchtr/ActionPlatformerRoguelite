namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Relic-owned trigger that fires a fixed-damage Effect.
    /// </summary>
    public enum FixedDamageTrigger
    {
        DashContact = 0,
        KillNearby = 1,
        PeriodNearby = 2,
        DashPass = 3,
        PoisonedDeathNearby = 4,
        PeriodSelfSpend = 5,
    }
}
