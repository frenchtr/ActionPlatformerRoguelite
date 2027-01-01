using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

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
            var loadout = this.Situation.Host.WeaponLoadout;
            loadout?.AddForwardReach(this.amount);
        }
    }
}
