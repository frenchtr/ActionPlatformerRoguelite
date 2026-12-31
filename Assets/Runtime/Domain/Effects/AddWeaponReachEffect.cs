using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddWeaponReachEffect : Effect
    {
        private readonly float amount;

        public AddWeaponReachEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = EffectStatResolver.Resolve<IWeaponLoadout>(this.Situation.Subject);
            loadout?.AddForwardReach(this.amount);
        }
    }
}
