namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Shared query for the late-telegraph / pre-impact defense window used by parry
    /// (APR-135) and timed block (APR-145). Does not own block chip or riposte behaviour.
    /// </summary>
    public interface IPreImpactDefenseWindowSource
    {
        bool IsInPreImpactDefenseWindow { get; }

        float RemainingPreImpactDefenseWindow { get; }
    }
}
