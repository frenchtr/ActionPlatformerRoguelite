using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public enum JumpTuningField
    {
        JumpSpeed = 0,
        AirJumpSpeed = 1,
        MaxAirJumps = 2,
        WallJumpUpSpeed = 3,
        WallJumpPushSpeed = 4,
        CoyoteTime = 5,
        BufferTime = 6,
        JumpCutMultiplier = 7,
    }

    public sealed class AdjustJumpTuningEffect : Effect
    {
        private readonly JumpTuningField field;
        private readonly float amount;

        public AdjustJumpTuningEffect(EffectPayload payload, JumpTuningField field, float amount)
            : base(payload)
        {
            this.field = field;
            this.amount = amount;
        }

        public AdjustJumpTuningEffect(EffectSituation situation, JumpTuningField field, float amount)
            : base(situation)
        {
            this.field = field;
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var tuning = this.Host.JumpTuning;
            if (tuning == null)
            {
                return;
            }

            switch (this.field)
            {
                case JumpTuningField.JumpSpeed:
                    tuning.JumpSpeed += this.amount;
                    break;
                case JumpTuningField.AirJumpSpeed:
                    tuning.AirJumpSpeed += this.amount;
                    break;
                case JumpTuningField.MaxAirJumps:
                    tuning.MaxAirJumps += (int)this.amount;
                    break;
                case JumpTuningField.WallJumpUpSpeed:
                    tuning.WallJumpUpSpeed += this.amount;
                    break;
                case JumpTuningField.WallJumpPushSpeed:
                    tuning.WallJumpPushSpeed += this.amount;
                    break;
                case JumpTuningField.CoyoteTime:
                    tuning.CoyoteTime += this.amount;
                    break;
                case JumpTuningField.BufferTime:
                    tuning.BufferTime += this.amount;
                    break;
                case JumpTuningField.JumpCutMultiplier:
                    tuning.JumpCutMultiplier += this.amount;
                    break;
            }
        }
    }
}
