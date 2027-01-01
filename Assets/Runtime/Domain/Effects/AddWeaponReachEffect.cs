using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddWeaponReachEffect : Effect
    {
        private readonly float amount;

        public AddWeaponReachEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.WeaponLoadout;
            loadout?.AddForwardReach(this.amount);
        }
    }
}
