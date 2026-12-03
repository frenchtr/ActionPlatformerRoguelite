namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Pure helper deciding when a boss or elite has crossed into its enraged second phase.
    /// A threshold of zero (or less) disables phase two.
    /// </summary>
    public static class BossPhaseTuning
    {
        public static bool IsPhaseTwo(float currentHealth, float maximumHealth, float thresholdRatio)
        {
            if (thresholdRatio <= 0f || maximumHealth <= 0f)
            {
                return false;
            }

            return currentHealth / maximumHealth <= thresholdRatio;
        }
    }
}
