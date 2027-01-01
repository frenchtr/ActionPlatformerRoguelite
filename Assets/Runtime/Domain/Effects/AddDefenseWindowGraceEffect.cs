using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddDefenseWindowGraceEffect : Effect
    {
        private readonly float amount;

        public AddDefenseWindowGraceEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddDefenseWindowGraceEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var grace = this.Host.DefenseWindowGrace;
            grace?.Add(this.amount);
        }
    }
}
