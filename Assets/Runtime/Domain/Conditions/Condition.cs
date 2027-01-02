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

        public void Apply(ConditionPayload payload)
        {
            this.OnApplied(payload);
        }

        public void Tick(ConditionPayload payload)
        {
            this.OnTicked(payload);
        }

        public void Expire(ConditionPayload payload)
        {
            this.OnExpired(payload);
        }

        public void Dispel(ConditionPayload payload)
        {
            this.OnDispelled(payload);
        }

        public void Remove(ConditionPayload payload)
        {
            this.OnRemoved(payload);
        }

        internal void AddMagnitude(float amount)
        {
            if (amount > 0f)
            {
                this.Magnitude += amount;
            }
        }

        private void OnApplied(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnAppliedEntries, payload);
        }

        private void OnTicked(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnTickedEntries, payload);
        }

        private void OnExpired(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnExpiredEntries, payload);
        }

        private void OnDispelled(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnDispelledEntries, payload);
        }

        private void OnRemoved(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnRemovedEntries, payload);
        }

        private void RunEffects(EffectEntry[] entries, ConditionPayload payload)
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

                EffectPayload effectPayload;
                if (entry.Ratio == 0f)
                {
                    // Ratio 0 ignores Condition Magnitude. Payload Magnitude stays unset
                    // so effects keep their own authored value.
                    effectPayload = new EffectPayload(
                        EffectHosts.ForObject(payload.Subject),
                        source,
                        originator);
                }
                else
                {
                    effectPayload = new EffectPayload(
                        EffectHosts.ForObject(payload.Subject),
                        source,
                        originator,
                        magnitude: ConditionFactor.OwnerContribution(this.Magnitude, entry.Ratio),
                        deltaTime: payload.DeltaTime);
                }

                effectTemplate.Create(effectPayload)?.Invoke();
            }
        }
    }
}
