using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RestoreManaEffect : Effect
    {
        private readonly float amount;

        public RestoreManaEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            if (this.amount == 0f)
            {
                return;
            }

            var mana = this.Host.Mana;
            mana?.Restore(this.Source as IManaRestoreSource, this.amount);
        }
    }
}
