using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
{
    [CreateAssetMenu(
        fileName = "Relic",
        menuName = "Action Platformer/Relics/Relic")]
    public sealed class RelicDefinition : ScriptableObject, IRelic, IOffering, IHealingSource
    {
        [SerializeField]
        private string id;
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private Sprite icon;
        [SerializeField]
        private RelicEffectType effectType;
        [SerializeField]
        private float amount = 10f;
        [SerializeField]
        private ConditionTemplate conditionOnKill;
        [SerializeField]
        private ConditionTemplate acquiredCondition;
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private bool requiresMetaUnlock;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public OfferingKind Kind => OfferingKind.Relic;

        public RelicEffectType EffectType => this.effectType;

        public float Amount => this.amount;

        public ConditionTemplate ConditionOnKill => this.conditionOnKill;

        public ConditionTemplate AcquiredCondition => this.acquiredCondition;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public bool RequiresMetaUnlock => this.requiresMetaUnlock;

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IRelicInventory>(out var inventory))
            {
                return false;
            }

            return !inventory.Owns(this);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IRelicInventory>(out var inventory))
            {
                return;
            }

            if (!inventory.TryAdd(this))
            {
                return;
            }

            this.OnAcquired(host);
        }

        public void OnAcquired(IOfferingHost host)
        {
            if (host == null)
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
                return;
            }

            switch (this.effectType)
            {
                case RelicEffectType.IncreaseMaximumHealth:
                    this.ApplyMaximumHealth(host);
                    break;
                case RelicEffectType.IncreaseWeaponDamage:
                    this.ApplyWeaponDamage(host);
                    break;
                case RelicEffectType.ReduceAbilityCooldown:
                    this.ApplyAbilityCooldown(host);
                    break;
                case RelicEffectType.ApplyConditionOnKill:
                    this.ApplyConditionOnKill(host);
                    break;
                case RelicEffectType.AbilitiesSpendHealthInsteadOfMana:
                    this.ApplyAbilitiesSpendHealthInsteadOfMana(host);
                    break;
                case RelicEffectType.EnableDashContactDamage:
                    this.ApplyDashContactDamage(host);
                    break;
                case RelicEffectType.ManaBarrier:
                    this.ApplyManaBarrier(host);
                    break;
            }
        }

        private void ApplyMaximumHealth(IOfferingHost host)
        {
            if (!host.TryGet<IHasHealth>(out var hasHealth) || hasHealth.Health == null)
            {
                return;
            }

            if (hasHealth.Health is not Runtime.Health.Health health)
            {
                return;
            }

            health.Maximum.Base += this.amount;
            health.Heal(this, this.amount);
        }

        private void ApplyWeaponDamage(IOfferingHost host)
        {
            if (!host.TryGet<IWeaponLoadout>(out var loadout) || loadout.Damage is not Stat damage)
            {
                return;
            }

            damage.Base += this.amount;
        }

        private void ApplyAbilityCooldown(IOfferingHost host)
        {
            if (!host.TryGet<IAbilityLoadout>(out var loadout))
            {
                return;
            }

            var next = Mathf.Max(0.5f, loadout.CooldownDuration - this.amount);
            loadout.SetCooldownDuration(next);
        }

        private void ApplyConditionOnKill(IOfferingHost host)
        {
            if (this.conditionOnKill == null)
            {
                return;
            }

            if (!host.TryGet<IConditionOnKillRelay>(out var relay))
            {
                return;
            }

            relay.Add(this.conditionOnKill);
        }

        private void ApplyAbilitiesSpendHealthInsteadOfMana(IOfferingHost host)
        {
            if (!host.TryGet<IAbilityLoadout>(out var loadout))
            {
                return;
            }

            loadout.ConvertManaCostToHealthCost();
        }

        private void ApplyDashContactDamage(IOfferingHost host)
        {
            if (!host.TryGet<IDashContactDamage>(out var dashContact))
            {
                return;
            }

            dashContact.Enable(this.amount);
        }

        private void ApplyManaBarrier(IOfferingHost host)
        {
            if (!TryResolveConditionBank(host, out var bank))
            {
                return;
            }

            var template = this.acquiredCondition != null
                ? this.acquiredCondition
                : this.RuntimeManaBarrierTemplate();
            var source = bank is Component component ? component.gameObject : null;
            var before = bank.Conditions.Count;
            bank.Apply(template, source);

            for (var i = before; i < bank.Conditions.Count; i++)
            {
                if (bank.Conditions[i] is Condition condition)
                {
                    condition.ArmSpendManaUntilRemoved();
                }
            }
        }

        private ConditionTemplate runtimeManaBarrierTemplate;

        private ConditionTemplate RuntimeManaBarrierTemplate()
        {
            if (this.runtimeManaBarrierTemplate != null)
            {
                return this.runtimeManaBarrierTemplate;
            }

            this.runtimeManaBarrierTemplate = ConditionTemplate.CreateRuntime(
                "mana-barrier",
                "Mana Barrier",
                0f,
                1,
                true,
                ConditionIncomingMitigation.SpendManaBeforeHealth);
            return this.runtimeManaBarrierTemplate;
        }

        private static bool TryResolveConditionBank(IOfferingHost host, out IConditionBank bank)
        {
            if (host != null && host.TryGet(out bank) && bank != null)
            {
                return true;
            }

            if (host is Component component)
            {
                bank = component.GetComponent<IConditionBank>()
                    ?? component.GetComponentInParent<IConditionBank>(true)
                    ?? component.GetComponentInChildren<IConditionBank>(true);
                return bank != null;
            }

            bank = null;
            return false;
        }
    }
}
