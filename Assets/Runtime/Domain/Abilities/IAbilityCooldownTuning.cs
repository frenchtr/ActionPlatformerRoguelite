namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Mutable cooldown source for an ability cast pipeline. <see cref="CooldownCost"/>
    /// and staged costs such as Shadowstep implement it so the caster, HUD, and loadout
    /// facades can read and tune the clock without knowing the cost type.
    /// </summary>
    public interface IAbilityCooldownTuning : IAbilityCooldown
    {
        void SetDuration(float value);

        void ResetCooldown();
    }
}
