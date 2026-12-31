namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Published when the victory fanfare should start, after the boss-death beat.
    /// </summary>
    public readonly struct BossVictoryFanfareRequestedSignal
    {
        public BossVictoryFanfareRequest Request { get; init; }
    }
}
