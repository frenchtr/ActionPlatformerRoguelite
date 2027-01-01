using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public sealed class Condition : ICondition, IIncomingDamageMitigator, IManaSpendSource
    {
        private readonly ConditionTemplate template;
        private HealthModel registeredHealth;
        private ManaBehaviour manaBehaviour;
        private ConditionIncomingMitigation mitigation;
        private bool staysUntilRemoved;
        private float absorptionRatio = 0.5f;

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
            this.mitigation = template != null
                ? template.IncomingMitigation
                : ConditionIncomingMitigation.None;
            this.staysUntilRemoved = template != null
                && (template.PersistsUntilRemoved
                    || template.IncomingMitigation != ConditionIncomingMitigation.None);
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

        /// <summary>
        /// Relic apply arms the live condition so a duration of 0, or a template whose
        /// new fields did not load, still spends mana until the bank removes it.
        /// </summary>
        internal void ArmSpendManaUntilRemoved()
        {
            this.mitigation = ConditionIncomingMitigation.SpendManaBeforeHealth;
            this.staysUntilRemoved = true;
            this.TryRegisterMitigator();
        }

        public void SetAbsorptionRatio(float ratio)
        {
            if (ratio < 0f)
            {
                ratio = 0f;
            }

            if (ratio > 1f)
            {
                ratio = 1f;
            }

            this.absorptionRatio = ratio;
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (this.mitigation != ConditionIncomingMitigation.SpendManaBeforeHealth || amount <= 0f)
            {
                return amount;
            }

            var pool = this.ResolveMana();
            if (pool == null || pool.Current.Value <= 0f)
            {
                return amount;
            }

            // The rank's share of each hit can be paid from mana. The rest still lands
            // on health, and an empty mana pool lets the hit through.
            var absorbable = amount * this.absorptionRatio;
            var spent = Mathf.Min(absorbable, pool.Current.Value);
            if (spent <= 0f)
            {
                return amount;
            }

            pool.Spend(this, spent);
            return amount - spent;
        }

        private void OnApplied(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnAppliedEntries, payload);
            this.TryRegisterMitigator();
            this.ArmChill();
        }

        private void OnTicked(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnTickedEntries, payload);
            this.TryRegisterMitigator();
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
            this.UnregisterMitigator();
            this.ClearChill();
            this.RunEffects(this.template?.OnRemovedEntries, payload);
        }

        private void ArmChill()
        {
            if (this.template == null || !this.template.AppliesChill || this.Bank is not Component bank)
            {
                return;
            }

            ChillMark.Arm(bank.gameObject, this.template.Duration, this.template.ChillScale);
        }

        private void ClearChill()
        {
            if (this.template == null || !this.template.AppliesChill || this.Bank is not Component bank)
            {
                return;
            }

            ChillMark.Clear(bank.gameObject);
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredHealth != null
                || this.mitigation == ConditionIncomingMitigation.None)
            {
                return;
            }

            var healthBehaviour = this.FindBehaviour<HealthBehaviour>();
            if (healthBehaviour?.Health == null)
            {
                return;
            }

            healthBehaviour.Health.AddDamageMitigator(this);
            this.registeredHealth = healthBehaviour.Health;
        }

        private void UnregisterMitigator()
        {
            if (this.registeredHealth == null)
            {
                return;
            }

            this.registeredHealth.RemoveDamageMitigator(this);
            this.registeredHealth = null;
        }

        private IMana ResolveMana()
        {
            if (this.manaBehaviour == null)
            {
                this.manaBehaviour = this.FindBehaviour<ManaBehaviour>();
            }

            return this.manaBehaviour != null ? this.manaBehaviour.Mana : null;
        }

        private T FindBehaviour<T>() where T : Component
        {
            if (this.Bank is not Component component)
            {
                return null;
            }

            return component.GetComponent<T>()
                ?? component.GetComponentInParent<T>(true)
                ?? component.GetComponentInChildren<T>(true);
        }

        private void RunEffects(EffectEntry[] entries, ConditionPayload payload)
        {
            if (entries == null || entries.Length == 0)
            {
                return;
            }

            var source = EffectSource.FromCondition(this);
            var originator = this.Originator != null
                ? this.Originator
                : this.Source as GameObject;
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
