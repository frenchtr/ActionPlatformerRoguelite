using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAbilityCostEffect : Effect
    {
        private readonly float amount;

        public ReduceAbilityCostEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = EffectStatResolver.Resolve<IAbilityLoadout>(this.Situation.Subject);
            loadout?.ReduceCost(this.amount);
        }
    }
}
