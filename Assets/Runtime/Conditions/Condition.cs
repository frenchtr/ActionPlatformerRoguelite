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
            this.TryRegisterMitigator();
        }

        public void OnTicked(EffectContext context)
        {
            this.RunEffects(this.template?.OnTickedEffects, context);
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
            if (this.template == null
                || this.template.IncomingMitigation != ConditionIncomingMitigation.SpendManaBeforeHealth
                || amount <= 0f)
            {
                return amount;
            }

            var pool = this.ResolveMana();
            if (pool == null || pool.Current.Value <= 0f)
            {
                return amount;
            }

            var spent = Mathf.Min(amount, pool.Current.Value);
            pool.Spend(this, spent);
            return amount - spent;
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredHealth != null
                || this.template == null
                || this.template.IncomingMitigation == ConditionIncomingMitigation.None)
            {
                return;
            }

            var healthBehaviour = this.ResolveHealthBehaviour();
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

        private HealthBehaviour ResolveHealthBehaviour()
        {
            if (this.Bank is not Component component)
            {
                return null;
            }

            return component.GetComponent<HealthBehaviour>()
                ?? component.GetComponentInParent<HealthBehaviour>();
        }

        private IMana ResolveMana()
        {
            if (this.Bank is not Component component)
            {
                return null;
            }

            var hasMana = component.GetComponent<IHasMana>()
                ?? component.GetComponentInParent<IHasMana>();
            return hasMana?.Mana;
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
