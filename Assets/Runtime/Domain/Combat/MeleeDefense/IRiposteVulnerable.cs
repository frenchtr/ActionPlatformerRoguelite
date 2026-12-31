namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense
{
    /// <summary>
    /// Post-deflect vulnerability on an enemy. A follow-up Attack during the window is a riposte (APR-146).
    /// Block / timed block must not arm this — only a successful deflect does.
    /// </summary>
    public interface IRiposteVulnerable
    {
        bool IsRiposteVulnerable { get; }

        void ArmRiposteVulnerability(float duration);

        /// <summary>
        /// Consumes an open riposte window for one bonus Attack hit.
        /// </summary>
        bool TryConsumeRiposte();
    }
}
