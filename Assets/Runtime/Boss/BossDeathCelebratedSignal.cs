namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Published when the boss-death Timeline signal says the death beat is over.
    /// <see cref="BossClearFlow"/> starts the victory fanfare after this, then opens the offering.
    /// </summary>
    public readonly struct BossDeathCelebratedSignal
    {
    }
}
