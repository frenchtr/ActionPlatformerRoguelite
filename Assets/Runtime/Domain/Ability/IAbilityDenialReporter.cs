namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    /// <summary>
    /// Reports a failed activation attempt. Not called from <see cref="IAbilityCondition.Evaluate"/> polls.
    /// </summary>
    public interface IAbilityDenialReporter
    {
        void ReportDenied(AbilityContext context);
    }
}
