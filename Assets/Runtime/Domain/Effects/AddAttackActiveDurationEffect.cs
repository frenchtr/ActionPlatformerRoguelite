using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddAttackActiveDurationEffect : Effect
    {
        private readonly float amount;

        public AddAttackActiveDurationEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = EffectStatResolver.Resolve<IWeaponLoadout>(this.Situation.Subject);
            loadout?.AddActiveDuration(this.amount);
        }
    }
}
