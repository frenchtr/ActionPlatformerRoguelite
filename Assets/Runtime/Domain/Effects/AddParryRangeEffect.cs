using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddParryRangeEffect : Effect
    {
        private readonly float amount;

        public AddParryRangeEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddParryRangeEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = this.Host.ParryTuning;
            if (tuning == null)
            {
                return;
            }

            tuning.ParryRange += this.amount;
        }
    }
}
