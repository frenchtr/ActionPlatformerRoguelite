using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddDashContactDamageEffect : Effect
    {
        private readonly float amount;

        public AddDashContactDamageEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var dashContact = this.Situation.Host.DashContactDamage;
            dashContact?.AddDamage(this.amount);
        }
    }
}
