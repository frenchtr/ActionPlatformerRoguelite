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

            bank.Apply(
                this.conditionTemplate,
                this.SourceObject,
                this.ResolveOriginator(),
                this.Payload.Magnitude);
        }

        private GameObject ResolveOriginator()
        {
            if (this.Payload.Originator != null)
            {
                return this.Payload.Originator;
            }

            if (this.SourceObject is GameObject gameObject)
            {
                return gameObject;
            }

            if (this.SourceObject is Condition condition)
            {
                return condition.Originator;
            }

            if (this.Host?.HostComponent is Component component)
            {
                return component.gameObject;
            }

            return null;
        }
    }
}
