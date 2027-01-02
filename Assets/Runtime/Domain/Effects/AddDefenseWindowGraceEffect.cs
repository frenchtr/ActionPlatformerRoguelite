using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddDefenseWindowGraceEffect : Effect
    {
        private readonly float amount;

        public AddDefenseWindowGraceEffect(EffectContext context, float amount)
            : base(context)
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
