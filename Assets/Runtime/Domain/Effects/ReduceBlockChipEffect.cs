using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceBlockChipEffect : Effect
    {
        private readonly float amount;

        public ReduceBlockChipEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public ReduceBlockChipEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = this.Host.BlockTuning;
            if (tuning == null)
            {
                return;
            }

            tuning.CaptureBaseline();
            tuning.ChipDamageFraction = Mathf.Max(0f, tuning.ChipDamageFraction - this.amount);
        }
    }
}
