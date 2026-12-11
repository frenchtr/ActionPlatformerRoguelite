using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddBoonMagnitudeEffect : Effect
    {
        private readonly string key;
        private readonly float amount;

        public AddBoonMagnitudeEffect(EffectSituation situation, string key, float amount)
            : base(situation)
        {
            this.key = key;
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            EffectStatResolver.Resolve<IBoonRules>(this.Situation.Subject)?.AddMagnitude(this.key, this.amount);
        }
    }
}
