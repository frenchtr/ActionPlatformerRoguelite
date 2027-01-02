using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Registers the Mana Strike weapon-hit effect with its authored Mana cost.
    /// </summary>
    public sealed class RegisterManaStrikeHitEffect : Effect
    {
        private readonly float baseCost;

        public RegisterManaStrikeHitEffect(EffectContext context, float baseCost)
            : base(context)
        {
            this.baseCost = baseCost;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Host.ManaStrikeHitRelay
                ?? this.Context.Originator?.GetComponent<IManaStrikeHitRelay>();
            relay?.Register(this.baseCost);
        }
    }
}
