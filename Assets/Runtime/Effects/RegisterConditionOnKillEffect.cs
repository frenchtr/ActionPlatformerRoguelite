using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class RegisterConditionOnKillEffect : Effect
    {
        private readonly IConditionTemplate conditionTemplate;

        public RegisterConditionOnKillEffect(EffectSituation situation, IConditionTemplate conditionTemplate)
            : base(situation)
        {
            this.conditionTemplate = conditionTemplate;
        }

        protected override void InvokeEffect()
        {
            if (this.conditionTemplate == null)
            {
                return;
            }

            var relay = EffectStatResolver.Resolve<IConditionOnKillRelay>(this.Situation.Subject);
            relay?.Add(this.conditionTemplate);
        }
    }
}
