namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Player-owned Mana Strike hit. Cost and bonus damage stay equal.
    /// Overcharge stacks raise both by a flat amount.
    /// </summary>
    public interface IManaStrikeHitRelay
    {
        /// <summary>
        /// Live Mana cost and bonus damage. Zero when Mana Strike is not registered.
        /// </summary>
        float Cost { get; }

        /// <summary>
        /// True after Mana Strike registers its hit effect.
        /// </summary>
        bool IsRegistered { get; }

        /// <summary>
        /// Flat bonus from Overcharge stacks.
        /// </summary>
        float Bonus { get; }

        void Register(float baseCost);

        void AddCost(float amount);

        /// <summary>
        /// Tries to spend the live Mana cost. When paid, adds the same amount
        /// as flat damage. When unpaid, leaves Mana and the hit unchanged.
        /// </summary>
        float ApplyToWeaponHit(float damage);

        void Clear();
    }
}
