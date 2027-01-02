using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAttackRecoveryEffect : Effect
    {
        private readonly float amount;

        public ReduceAttackRecoveryEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.WeaponLoadout;
            loadout?.ReduceRecoveryDuration(this.amount);
        }
    }
}
