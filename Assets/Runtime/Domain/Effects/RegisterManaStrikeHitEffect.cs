using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Registers the Mana Strike weapon-hit effect with its authored Mana cost.
    /// </summary>
    public sealed class RegisterManaStrikeHitEffect : Effect
    {
        private readonly float baseCost;

        public RegisterManaStrikeHitEffect(EffectPayload payload, float baseCost)
            : base(payload)
        {
            this.baseCost = baseCost;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Host.ManaStrikeHitRelay
                ?? this.Payload.Originator?.GetComponent<IManaStrikeHitRelay>();
            relay?.Register(this.baseCost);
        }
    }
}
