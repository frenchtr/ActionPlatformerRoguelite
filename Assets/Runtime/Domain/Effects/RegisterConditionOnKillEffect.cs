using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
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

            var relay = this.Situation.Host.ConditionOnKillRelay;
            relay?.Add(this.conditionTemplate);
        }
    }
}
