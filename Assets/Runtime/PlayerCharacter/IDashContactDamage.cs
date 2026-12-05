namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Host capability for the dash contact-damage relic rule.
    /// </summary>
    public interface IDashContactDamage
    {
        bool IsEnabled { get; }

        float Damage { get; }

        void Enable(float damage);

        /// <summary>
        /// When the base dash duration has elapsed, return true to keep dashing until
        /// the player capsule is clear of other damageables or a fail-safe expires.
        /// </summary>
        bool TryDeferDashEnd(float deltaTime);
    }
}
