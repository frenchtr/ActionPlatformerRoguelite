using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAbilityCostEffect : Effect
    {
        private readonly float amount;

        public ReduceAbilityCostEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.AbilityLoadout;
            loadout?.ReduceCost(this.amount);
        }
    }
}
