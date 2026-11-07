namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityLoadout
    {
        IAbilityCooldown Cooldown { get; }
        float CooldownDuration { get; }

        void SetCooldownDuration(float duration);
    }
}
