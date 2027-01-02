using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public sealed class Condition : ICondition
    {
        private readonly ConditionTemplate template;
        private bool staysUntilRemoved;

        public Condition(
            ConditionTemplate template,
            object source,
            GameObject originator,
            IConditionBank bank,
            float magnitude)
        {
            this.template = template;
            this.Source = source;
            this.Originator = originator;
            this.Bank = bank;
            this.Magnitude = magnitude;
            this.Time = template != null ? template.Duration : 0f;
            this.staysUntilRemoved = template != null && template.PersistsUntilRemoved;
        }

        /// <summary>
        /// True when <see cref="ConditionBank.Tick"/> must not expire this condition.
        /// </summary>
        public bool StaysUntilRemoved => this.staysUntilRemoved;

        public IConditionTemplate Template => this.template;

        public object Source { get; }

        public GameObject Originator { get; }

        public IConditionBank Bank { get; }

        public float Magnitude { get; set; }

        public float Time { get; set; }

        public void Apply(ConditionContext context)
        {
            this.OnApplied(context);
        }

        public void Tick(ConditionContext context)
        {
            this.OnTicked(context);
        }

        public void Expire(ConditionContext context)
        {
            this.OnExpired(context);
        }

        public void Dispel(ConditionContext context)
        {
            this.OnDispelled(context);
        }

        public void Remove(ConditionContext context)
        {
            this.OnRemoved(context);
        }

        internal void AddMagnitude(float amount)
        {
            if (amount > 0f)
            {
                this.Magnitude += amount;
            }
        }

        private void OnApplied(ConditionContext context)
        {
            this.RunEffects(this.template?.OnAppliedEntries, context);
        }

        private void OnTicked(ConditionContext context)
        {
            this.RunEffects(this.template?.OnTickedEntries, context);
        }

        private void OnExpired(ConditionContext context)
        {
            this.RunEffects(this.template?.OnExpiredEntries, context);
        }

        private void OnDispelled(ConditionContext context)
        {
            this.RunEffects(this.template?.OnDispelledEntries, context);
        }

        private void OnRemoved(ConditionContext context)
        {
            this.RunEffects(this.template?.OnRemovedEntries, context);
        }

        private void RunEffects(EffectEntry[] entries, ConditionContext context)
        {
            if (entries == null || entries.Length == 0)
            {
                return;
            }

            var source = this;
            var originator = this.Originator != null
                ? this.Originator
                : this.Source as GameObject
                    ?? (this.Source as IGameObjectEffectSource)?.GameObject;
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var effectTemplate = entry.Effect;
                if (effectTemplate == null)
                {
                    continue;
                }

                EffectContext effectContext;
                if (entry.Ratio == 0f)
                {
                    // Ratio 0 ignores Condition Magnitude. Context Magnitude stays unset
                    // so effects keep their own authored value.
                    effectContext = new EffectContext(
                        EffectHosts.ForObject(context.Subject),
                        source,
                        originator);
                }
                else
                {
                    effectContext = new EffectContext(
                        EffectHosts.ForObject(context.Subject),
                        source,
                        originator,
                        magnitude: ConditionFactor.OwnerContribution(this.Magnitude, entry.Ratio),
                        deltaTime: context.DeltaTime);
                }

                effectTemplate.Create(effectContext)?.Invoke();
            }
        }
    }
}
