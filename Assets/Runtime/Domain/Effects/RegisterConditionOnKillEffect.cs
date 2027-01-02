using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RegisterConditionOnKillEffect : Effect
    {
        private readonly IConditionTemplate conditionTemplate;

        public RegisterConditionOnKillEffect(EffectContext context, IConditionTemplate conditionTemplate)
            : base(context)
        {
            this.conditionTemplate = conditionTemplate;
        }

        protected override void InvokeEffect()
        {
            if (this.conditionTemplate == null)
            {
                return;
            }

            var relay = this.Host.ConditionOnKillRelay;
            relay?.Add(
                this.conditionTemplate,
                this.Source,
                this.ResolveOriginator(),
                this.Context.Magnitude);
        }

        private GameObject ResolveOriginator()
        {
            if (this.Context.Originator != null)
            {
                return this.Context.Originator;
            }

            if (this.Source is IGameObjectEffectSource identity)
            {
                return identity.GameObject;
            }

            if (this.Source is ICondition condition)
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
