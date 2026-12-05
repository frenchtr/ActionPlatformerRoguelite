namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityLoadout
    {
        IAbilityCooldown Cooldown { get; }
        float CooldownDuration { get; }

        bool IsEvolved { get; }

        void SetCooldownDuration(float duration);

        void Evolve(float cooldownReduction);

        void Reset();

        void ConvertManaCostToHealthCost();
    }
}
