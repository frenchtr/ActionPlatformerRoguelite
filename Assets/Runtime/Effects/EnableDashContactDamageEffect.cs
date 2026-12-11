using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class EnableDashContactDamageEffect : Effect
    {
        private readonly float damage;

        public EnableDashContactDamageEffect(EffectSituation situation, float damage)
            : base(situation)
        {
            this.damage = damage;
        }

        protected override void InvokeEffect()
        {
            var dashContact = EffectStatResolver.Resolve<IDashContactDamage>(this.Situation.Subject);
            dashContact?.Enable(this.damage);
        }
    }
}
