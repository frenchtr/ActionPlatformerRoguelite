using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddDashContactDamageEffect : Effect
    {
        private readonly float amount;

        public AddDashContactDamageEffect(EffectContext context, float amount)
            : base(context)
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
