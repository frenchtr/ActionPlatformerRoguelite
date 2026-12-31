using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class HealEffect : Effect
    {
        private readonly float amount;

        public HealEffect(EffectSituation situation, float amount)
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

            var health = EffectStatResolver.ResolveHealth(this.Situation.Subject);
            health?.Heal(this.Situation.Source as IHealingSource, this.amount);
        }
    }
}
