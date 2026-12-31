namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Published when the boss-death Timeline signal says the death beat is over.
    /// <see cref="BossClearFlow"/> starts the victory fanfare after this, then banks meta currency.
    /// </summary>
    public readonly struct BossDeathCelebratedSignal
    {
    }
}
