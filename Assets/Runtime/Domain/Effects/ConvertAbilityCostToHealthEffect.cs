using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ConvertAbilityCostToHealthEffect : Effect
    {
        public ConvertAbilityCostToHealthEffect(EffectContext context)
            : base(context)
        {
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.AbilityLoadout;
            loadout?.SetSpendsHealthInsteadOfMana(true);
        }
    }
}
