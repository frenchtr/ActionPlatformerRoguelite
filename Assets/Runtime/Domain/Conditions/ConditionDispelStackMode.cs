namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public enum ConditionDispelStackMode
    {
        /// <summary>Dispel removes only the named Condition copy.</summary>
        One = 0,

        /// <summary>Dispel removes every live copy of the same template.</summary>
        All = 1,
    }
}
