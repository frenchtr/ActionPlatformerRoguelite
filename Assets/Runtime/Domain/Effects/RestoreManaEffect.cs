using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RestoreManaEffect : Effect
    {
        private readonly float amount;

        public RestoreManaEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            if (this.amount == 0f)
            {
                return;
            }

            var mana = EffectStatResolver.ResolveMana(this.Situation.Subject);
            mana?.Restore(this.Situation.Source as IManaRestoreSource, this.amount);
        }
    }
}
