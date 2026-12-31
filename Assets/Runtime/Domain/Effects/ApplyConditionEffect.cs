using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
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

            var bank = this.Situation.Host.ConditionBank;
            if (bank == null)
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

            if (situation.Host?.HostComponent is Component component)
            {
                return component.gameObject;
            }

            return null;
        }
    }
}
