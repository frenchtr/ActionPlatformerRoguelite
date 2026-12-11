using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class ApplyConditionEffect : Effect
    {
        private readonly IConditionTemplate conditionTemplate;

        public ApplyConditionEffect(EffectSituation situation, IConditionTemplate conditionTemplate)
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

            if (this.Situation.Subject is not IConditionBank bank)
            {
                return;
            }

            bank.Apply(this.conditionTemplate, ResolveSourceObject(this.Situation));
        }

        private static GameObject ResolveSourceObject(EffectSituation situation)
        {
            if (situation.Source is GameObject gameObject)
            {
                return gameObject;
            }

            if (situation.Source is Condition condition)
            {
                return condition.Source;
            }

            if (situation.Subject is Component component)
            {
                return component.gameObject;
            }

            return null;
        }
    }
}
