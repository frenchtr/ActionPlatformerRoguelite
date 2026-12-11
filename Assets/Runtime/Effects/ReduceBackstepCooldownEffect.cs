using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class ReduceBackstepCooldownEffect : Effect
    {
        public const float MinimumCooldown = 0.25f;

        private readonly float amount;

        public ReduceBackstepCooldownEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = EffectStatResolver.Resolve<IBackstepTuning>(this.Situation.Subject);
            if (tuning == null || this.amount <= 0f)
            {
                return;
            }

            tuning.Cooldown = Mathf.Max(MinimumCooldown, tuning.Cooldown - this.amount);
        }
    }
}
