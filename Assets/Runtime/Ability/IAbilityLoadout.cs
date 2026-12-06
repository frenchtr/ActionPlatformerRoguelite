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

        /// <summary>
        /// Toggles the authored mana cost off and a matching health cost on.
        /// The mana cost component stays so a later call with <c>false</c> can restore it.
        /// </summary>
        void SetSpendsHealthInsteadOfMana(bool spendHealth);
    }
}
