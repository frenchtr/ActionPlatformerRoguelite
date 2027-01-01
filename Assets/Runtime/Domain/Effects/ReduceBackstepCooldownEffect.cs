using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceBackstepCooldownEffect : Effect
    {
        public const float MinimumCooldown = 0.25f;

        private readonly float amount;

        public ReduceBackstepCooldownEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public ReduceBackstepCooldownEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = this.Host.BackstepTuning;
            if (tuning == null || this.amount <= 0f)
            {
                return;
            }

            tuning.Cooldown = Mathf.Max(MinimumCooldown, tuning.Cooldown - this.amount);
        }
    }
}
