using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public sealed class Condition : ICondition
    {
        private readonly ConditionTemplate template;

        public Condition(ConditionTemplate template, GameObject source, IConditionBank bank)
        {
            this.template = template;
            this.Source = source;
            this.Bank = bank;
            this.RemainingDuration = template != null ? template.Duration : 0f;
        }

        public string TemplateId => this.template != null ? this.template.Id : string.Empty;

        public IConditionTemplate Template => this.template;

        public GameObject Source { get; }

        public IConditionBank Bank { get; }

        public float RemainingDuration { get; set; }

        public void OnApplied(EffectContext context)
        {
            this.RunEffects(this.template?.OnAppliedEffects, context);
        }

        public void OnTicked(EffectContext context)
        {
            this.RunEffects(this.template?.OnTickedEffects, context);
        }

        public void OnExpired(EffectContext context)
        {
            this.RunEffects(this.template?.OnExpiredEffects, context);
        }

        public void OnRemoved(EffectContext context)
        {
            this.RunEffects(this.template?.OnRemovedEffects, context);
        }

        private void RunEffects(EffectTemplate[] templates, EffectContext context)
        {
            if (templates == null || templates.Length == 0)
            {
                return;
            }

            for (var i = 0; i < templates.Length; i++)
            {
                var effectTemplate = templates[i];
                if (effectTemplate == null)
                {
                    continue;
                }

                effectTemplate.Create()?.Apply(context);
            }
        }
    }
}
