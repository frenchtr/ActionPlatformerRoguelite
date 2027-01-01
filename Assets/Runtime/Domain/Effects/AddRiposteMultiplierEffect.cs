using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddRiposteMultiplierEffect : Effect
    {
        private readonly float amount;

        public AddRiposteMultiplierEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddRiposteMultiplierEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.WeaponLoadout;
            loadout?.AddRiposteMultiplier(this.amount);
        }
    }
}
