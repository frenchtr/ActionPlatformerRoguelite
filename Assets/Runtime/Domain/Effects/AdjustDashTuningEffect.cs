using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public enum DashTuningField
    {
        Speed = 0,
        Duration = 1,
        Cooldown = 2,
        InvulnerabilityDuration = 3,
        InvulnerabilityDelay = 4,
    }

    public sealed class AdjustDashTuningEffect : Effect
    {
        private readonly DashTuningField field;
        private readonly float amount;

        public AdjustDashTuningEffect(EffectPayload payload, DashTuningField field, float amount)
            : base(payload)
        {
            this.field = field;
            this.amount = amount;
        }

        public AdjustDashTuningEffect(EffectSituation situation, DashTuningField field, float amount)
            : base(situation)
        {
            this.field = field;
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = this.Host.DashTuning;
            if (tuning == null)
            {
                return;
            }

            switch (this.field)
            {
                case DashTuningField.Speed:
                    tuning.DashSpeed += this.amount;
                    break;
                case DashTuningField.Duration:
                    tuning.Duration += this.amount;
                    break;
                case DashTuningField.Cooldown:
                    tuning.Cooldown = Mathf.Max(0f, tuning.Cooldown - this.amount);
                    break;
                case DashTuningField.InvulnerabilityDuration:
                    // Added i-frames may outlast the ghosts by a short margin, and no further.
                    var fade = 0f;
                    if (this.Host.HostComponent is Component host)
                    {
                        var afterimage = host.GetComponent<DashAfterimage>();
                        if (afterimage != null)
                        {
                            fade = afterimage.FadeDuration;
                        }
                    }

                    var cap = tuning.Duration + fade + 0.05f;
                    tuning.InvulnerabilityDuration = Mathf.Min(
                        cap,
                        tuning.InvulnerabilityDuration + this.amount);
                    break;
                case DashTuningField.InvulnerabilityDelay:
                    tuning.InvulnerabilityDelay += this.amount;
                    break;
            }
        }
    }
}
