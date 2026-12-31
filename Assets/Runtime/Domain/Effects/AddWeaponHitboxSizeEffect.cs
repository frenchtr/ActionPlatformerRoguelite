using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddWeaponHitboxSizeEffect : Effect
    {
        private readonly float amount;

        public AddWeaponHitboxSizeEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Situation.Host.WeaponLoadout;
            loadout?.AddHitboxSize(this.amount);
        }
    }
}
