using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ConvertAbilityCostToHealthEffect : Effect
    {
        public ConvertAbilityCostToHealthEffect(EffectPayload payload)
            : base(payload)
        {
        }

        public ConvertAbilityCostToHealthEffect(EffectSituation situation)
            : base(situation)
        {
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.AbilityLoadout;
            loadout?.SetSpendsHealthInsteadOfMana(true);
        }
    }
}
