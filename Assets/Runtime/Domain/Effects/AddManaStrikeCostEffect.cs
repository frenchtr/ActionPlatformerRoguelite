using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Adds a flat amount to Mana Strike's Mana cost and bonus damage.
    /// </summary>
    public sealed class AddManaStrikeCostEffect : Effect
    {
        private readonly float amount;

        public AddManaStrikeCostEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Host.ManaStrikeHitRelay
                ?? this.Payload.Originator?.GetComponent<IManaStrikeHitRelay>();
            relay?.AddCost(this.amount);
        }
    }
}
