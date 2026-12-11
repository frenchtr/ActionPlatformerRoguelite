using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public enum DashTuningField
    {
        Speed = 0,
        Duration = 1,
        Cooldown = 2,
        InvulnerabilityDuration = 3,
        InvulnerabilityDelay = 4,
    }

    /// <summary>
    /// Retargets legacy dash offerings onto <see cref="IAdvanceTuning"/>.
    /// I-frame fields are no-ops; advance has no invulnerability (APR-264).
    /// </summary>
    public sealed class AdjustDashTuningEffect : Effect
    {
        private readonly DashTuningField field;
        private readonly float amount;

        public AdjustDashTuningEffect(EffectSituation situation, DashTuningField field, float amount)
            : base(situation)
        {
            this.field = field;
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = EffectStatResolver.Resolve<IAdvanceTuning>(this.Situation.Subject);
            if (tuning == null)
            {
                return;
            }

            switch (this.field)
            {
                case DashTuningField.Speed:
                    tuning.AdvanceSpeed += this.amount;
                    break;
                case DashTuningField.Duration:
                    tuning.Duration += this.amount;
                    break;
                case DashTuningField.Cooldown:
                    tuning.Cooldown = Mathf.Max(0f, tuning.Cooldown - this.amount);
                    break;
                case DashTuningField.InvulnerabilityDuration:
                case DashTuningField.InvulnerabilityDelay:
                    break;
            }
        }
    }
}
