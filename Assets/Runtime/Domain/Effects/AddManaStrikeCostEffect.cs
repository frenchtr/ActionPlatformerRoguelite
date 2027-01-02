using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Adds a flat amount to Mana Strike's Mana cost and bonus damage.
    /// </summary>
    public sealed class AddManaStrikeCostEffect : Effect
    {
        private readonly float amount;

        public AddManaStrikeCostEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Host.ManaStrikeHitRelay
                ?? this.Context.Originator?.GetComponent<IManaStrikeHitRelay>();
            relay?.AddCost(this.amount);
        }
    }
}
