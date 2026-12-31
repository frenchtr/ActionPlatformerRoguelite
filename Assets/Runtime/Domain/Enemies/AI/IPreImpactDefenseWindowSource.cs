namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Shared query for the late-telegraph / pre-impact defense window used by timed block
    /// (APR-145) and parry (APR-135). Does not own block chip or riposte behaviour.
    /// </summary>
    public interface IPreImpactDefenseWindowSource
    {
        bool IsInPreImpactDefenseWindow { get; }

        float RemainingPreImpactDefenseWindow { get; }
    }
}
