using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// A melee cast locks the body from the press through recovery (APR-265).
    /// A bow draw stays free because the cast has not started. Once the shot fires,
    /// windup, active, and recovery commit the same way. The lock adds no invulnerability.
    /// </summary>
    public static class AttackCommitment
    {
        public static bool IsCommitted(AbilityState state)
        {
            return state != AbilityState.Idle;
        }
    }
}
