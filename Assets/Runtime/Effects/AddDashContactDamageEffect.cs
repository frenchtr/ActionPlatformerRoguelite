using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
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
