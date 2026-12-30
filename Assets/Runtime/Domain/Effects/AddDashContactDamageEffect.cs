using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;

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
            var dashContact = EffectStatResolver.Resolve<IDashContactDamage>(this.Situation.Subject);
            dashContact?.AddDamage(this.amount);
        }
    }
}
