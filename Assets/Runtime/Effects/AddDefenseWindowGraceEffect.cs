using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddDefenseWindowGraceEffect : Effect
    {
        private readonly float amount;

        public AddDefenseWindowGraceEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var grace = EffectStatResolver.Resolve<DefenseWindowGrace>(this.Situation.Subject);
            grace?.Add(this.amount);
        }
    }
}
