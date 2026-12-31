namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite
{
    /// <summary>
    /// Published when the elite victory fanfare should start, before the offering draft.
    /// </summary>
    public readonly struct EliteVictoryFanfareRequestedSignal
    {
        public EliteVictoryFanfareRequest Request { get; init; }
    }
}
