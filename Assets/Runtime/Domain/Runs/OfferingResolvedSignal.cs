namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// The offering window finished a choice. A heal resolves here and grants no boon.
    /// </summary>
    public readonly struct OfferingResolvedSignal
    {
        public bool GrantedBoon { get; init; }
    }
}
