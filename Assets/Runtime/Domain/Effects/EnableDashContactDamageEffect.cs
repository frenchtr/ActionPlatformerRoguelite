using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class EnableDashContactDamageEffect : Effect
    {
        private readonly float damage;

        public EnableDashContactDamageEffect(EffectPayload payload, float damage)
            : base(payload)
        {
            this.damage = damage;
        }

        protected override void InvokeEffect()
        {
            var dashContact = this.Host.DashContactDamage;
            dashContact?.Enable(this.damage);
        }
    }
}
