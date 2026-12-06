using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddParryRangeEffect : Effect
    {
        private readonly float amount;

        public AddParryRangeEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = EffectStatResolver.Resolve<IParryTuning>(this.Situation.Subject);
            if (tuning == null)
            {
                return;
            }

            tuning.ParryRange += this.amount;
        }
    }
}
