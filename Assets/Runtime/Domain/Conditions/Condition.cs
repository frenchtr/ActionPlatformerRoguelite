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
        private float tickAccumulator;
        private float bonusTickPerSecond;

        public Condition(ConditionTemplate template, GameObject source, IConditionBank bank)
        {
            this.template = template;
            this.Source = source;
            this.Bank = bank;
            this.RemainingDuration = template != null ? template.Duration : 0f;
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

        public string TemplateId => this.template != null ? this.template.Id : string.Empty;

        public IConditionTemplate Template => this.template;

        public GameObject Source { get; }

        public IConditionBank Bank { get; }

        public float RemainingDuration { get; set; }

        public void OnApplied(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnAppliedEffects, payload);
            this.TryRegisterMitigator();
            this.ArmChill();
        }

        public void OnApplied(EffectContext context)
        {
            this.OnApplied(ToPayload(context));
        }

        public void OnTicked(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnTickedEffects, payload);
            this.TryRegisterMitigator();
            this.TickDamage(payload);
        }

        public void OnTicked(EffectContext context)
        {
            this.OnTicked(ToPayload(context));
        }

        internal void AddTickBonus(float amount)
        {
            if (amount > 0f)
            {
                this.bonusTickPerSecond += amount;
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

        public void OnExpired(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnExpiredEffects, payload);
        }

        public void OnExpired(EffectContext context)
        {
            this.OnExpired(ToPayload(context));
        }

        public void OnDispelled(ConditionPayload payload)
        {
            this.RunEffects(this.template?.OnDispelledEffects, payload);
        }

        public void OnDispelled(EffectContext context)
        {
            this.OnDispelled(ToPayload(context));
        }

        public void OnRemoved(ConditionPayload payload)
        {
            this.UnregisterMitigator();
            this.ClearChill();
            this.RunEffects(this.template?.OnRemovedEffects, payload);
        }

        public void OnRemoved(EffectContext context)
        {
            this.OnRemoved(ToPayload(context));
        }

        private void TickDamage(ConditionPayload payload)
        {
            var rate = (this.template != null ? this.template.TickDamagePerSecond : 0f) + this.bonusTickPerSecond;
            if (rate <= 0f || payload.DeltaTime <= 0f)
            {
                return;
            }

            var interval = this.template != null ? this.template.TickInterval : 1f;
            this.tickAccumulator += payload.DeltaTime;
            if (this.tickAccumulator < interval)
            {
                return;
            }

            var ticks = Mathf.FloorToInt(this.tickAccumulator / interval);
            this.tickAccumulator -= ticks * interval;
            if (this.Bank is not Component bank)
            {
                return;
            }

            var health = bank.GetComponent<IHasHealth>() ?? bank.GetComponentInParent<IHasHealth>();
            health?.Health?.TakeDamage(null, rate * ticks, DamageTypes.Physical);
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

        private void RunEffects(EffectTemplate[] templates, ConditionPayload payload)
        {
            if (templates == null || templates.Length == 0)
            {
                return;
            }

            var effectPayload = EffectPayloadAdapter.FromCondition(payload, this, this.Source);
            for (var i = 0; i < templates.Length; i++)
            {
                var effectTemplate = templates[i];
                if (effectTemplate == null)
                {
                    continue;
                }

                effectTemplate.Create(effectPayload)?.Invoke();
            }
        }

        private static ConditionPayload ToPayload(EffectContext context)
        {
            return new ConditionPayload(context.Target, context.DeltaTime);
        }
    }
}
