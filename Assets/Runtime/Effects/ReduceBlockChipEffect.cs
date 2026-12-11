using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class ReduceBlockChipEffect : Effect
    {
        private readonly float amount;

        public ReduceBlockChipEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = EffectStatResolver.Resolve<IBlockTuning>(this.Situation.Subject);
            if (tuning == null)
            {
                return;
            }

            tuning.CaptureBaseline();
            tuning.ChipDamageFraction = Mathf.Max(0f, tuning.ChipDamageFraction - this.amount);
        }
    }
}
