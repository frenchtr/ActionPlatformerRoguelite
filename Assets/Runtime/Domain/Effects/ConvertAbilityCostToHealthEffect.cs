using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ConvertAbilityCostToHealthEffect : Effect
    {
        public ConvertAbilityCostToHealthEffect(EffectSituation situation)
            : base(situation)
        {
        }

        protected override void InvokeEffect()
        {
            var loadout = EffectStatResolver.Resolve<IAbilityLoadout>(this.Situation.Subject);
            loadout?.SetSpendsHealthInsteadOfMana(true);
        }
    }
}
