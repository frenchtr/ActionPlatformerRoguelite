using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ApplyConditionEffect : Effect
    {
        private readonly IConditionTemplate conditionTemplate;

        public ApplyConditionEffect(EffectPayload payload, IConditionTemplate conditionTemplate)
            : base(payload)
        {
            this.conditionTemplate = conditionTemplate;
        }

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

            var bank = this.Host.ConditionBank;
            if (bank == null)
            {
                return;
            }

            bank.Apply(this.conditionTemplate, this.ResolveOriginator());
        }

        private GameObject ResolveOriginator()
        {
            if (this.SourceObject is GameObject gameObject)
            {
                return gameObject;
            }

            if (this.SourceObject is Condition condition)
            {
                return condition.Source;
            }

            if (this.Payload.Originator != null)
            {
                return this.Payload.Originator;
            }

            if (this.Host?.HostComponent is Component component)
            {
                return component.gameObject;
            }

            return null;
        }
    }
}
