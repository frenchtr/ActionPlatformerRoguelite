namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// The whole Ability cast interface: ticks the cast, starts it, cancels it,
    /// and reports state plus the cooldown readout. Cost policy and component
    /// binding stay inside the cast module.
    /// </summary>
    public interface IAbilityCast
    {
        AbilityState State { get; }

        /// <summary>
        /// Cooldown readout. Null when the Ability is gated by charges instead.
        /// </summary>
        IAbilityCooldown Cooldown { get; }

        void Tick(float deltaTime);

        bool TryCast();

        bool Cancel(bool includeActive);
    }
}
