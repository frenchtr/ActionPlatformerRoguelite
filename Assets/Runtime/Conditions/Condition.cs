using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public sealed class Condition : ICondition, IIncomingDamageMitigator, IManaSpendSource
    {
        private readonly ConditionTemplate template;
        private HealthModel registeredHealth;
        private ManaBehaviour manaBehaviour;
        private ConditionIncomingMitigation mitigation;
        private bool staysUntilRemoved;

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

        public void OnApplied(EffectContext context)
        {
            this.RunEffects(this.template?.OnAppliedEffects, context);
            this.TryRegisterMitigator();
        }

        public void OnTicked(EffectContext context)
        {
            this.RunEffects(this.template?.OnTickedEffects, context);
            this.TryRegisterMitigator();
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

        public void OnExpired(EffectContext context)
        {
            this.RunEffects(this.template?.OnExpiredEffects, context);
        }

        public void OnDispelled(EffectContext context)
        {
            this.RunEffects(this.template?.OnDispelledEffects, context);
        }

        public void OnRemoved(EffectContext context)
        {
            this.UnregisterMitigator();
            this.RunEffects(this.template?.OnRemovedEffects, context);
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

            // Half of each hit can be paid from mana. The rest still lands on health,
            // so the barrier is a buffer and not a substitute for spacing.
            var absorbable = amount * 0.5f;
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

                var source = context.Condition != null ? (object)context.Condition : context.Source;
                var situation = new EffectSituation(context.Target, source);
                effectTemplate.Create(situation)?.Invoke();
            }
        }
    }
}
