using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddRiposteMultiplierEffect : Effect
    {
        private readonly float amount;

        public AddRiposteMultiplierEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.WeaponLoadout;
            loadout?.AddRiposteMultiplier(this.amount);
        }
    }
}
