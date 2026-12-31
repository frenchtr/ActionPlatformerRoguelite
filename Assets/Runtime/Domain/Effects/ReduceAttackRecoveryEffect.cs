using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAttackRecoveryEffect : Effect
    {
        private readonly float amount;

        public ReduceAttackRecoveryEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Situation.Host.WeaponLoadout;
            loadout?.ReduceRecoveryDuration(this.amount);
        }
    }
}
