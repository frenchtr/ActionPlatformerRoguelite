namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Bow-only scalars. Calls do nothing while a melee weapon is equipped.
    /// </summary>
    public interface IBowScalars
    {
        bool UsesBow { get; }

        void AddArrowLifetime(float amount);

        void AddTapDamageFraction(float amount);
    }
}
