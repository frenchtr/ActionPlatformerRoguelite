using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddDashContactDamageEffect : Effect
    {
        private readonly float amount;

        public AddDashContactDamageEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddDashContactDamageEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var dashContact = this.Host.DashContactDamage;
            dashContact?.AddDamage(this.amount);
        }
    }
}
