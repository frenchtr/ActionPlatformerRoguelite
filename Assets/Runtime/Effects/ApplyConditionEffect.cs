using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class ApplyConditionEffect : Effect
    {
        private readonly IConditionTemplate conditionTemplate;

        public ApplyConditionEffect(IConditionTemplate conditionTemplate)
        {
            this.conditionTemplate = conditionTemplate;
        }

        protected override void ApplyEffect(EffectContext context)
        {
            if (this.conditionTemplate == null)
            {
                return;
            }

            context.Target.Apply(this.conditionTemplate, context.Source);
        }
    }
}
