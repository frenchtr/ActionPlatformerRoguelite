using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAttackWindupEffect : Effect
    {
        private readonly float amount;

        public ReduceAttackWindupEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public ReduceAttackWindupEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = this.Host.WeaponLoadout;
            loadout?.ReduceWindupDuration(this.amount);
        }
    }
}
