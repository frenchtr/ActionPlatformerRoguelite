namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Settled condition factor: effectMagnitude + conditionMagnitude * entryRatio.
    /// </summary>
    public static class ConditionFactor
    {
        public static float Resolve(float effectMagnitude, float conditionMagnitude, float ratio)
        {
            return effectMagnitude + (conditionMagnitude * ratio);
        }

        public static float OwnerContribution(float conditionMagnitude, float ratio)
        {
            return conditionMagnitude * ratio;
        }
    }
}
