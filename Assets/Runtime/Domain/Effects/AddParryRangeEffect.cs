using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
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
            var tuning = this.Situation.Host.ParryTuning;
            if (tuning == null)
            {
                return;
            }

            tuning.ParryRange += this.amount;
        }
    }
}
