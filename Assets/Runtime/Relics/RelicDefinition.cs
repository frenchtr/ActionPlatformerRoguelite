using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
{
    [CreateAssetMenu(
        fileName = "Relic",
        menuName = "Action Platformer/Relics/Relic")]
    public sealed class RelicDefinition : ScriptableObject, IRelic, IBoon, IHealingSource, IOfferingPrerequisites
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
        private EffectTemplate[] effects;
        [SerializeField]
        private bool requiresMetaUnlock;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private BuildTag[] leanToward = System.Array.Empty<BuildTag>();
        [SerializeField]
        private BuildTag[] drop = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();
        [SerializeField]
        private BoonRuleId rule;
        [SerializeField]
        private float rulePrimary;
        [SerializeField]
        private float ruleSecondary;
        [SerializeField]
        private WeaponOfferFilter weaponFilter;
        [SerializeField]
        private VerbLock requiresVerb;
        [SerializeField]
        private string[] excludedIds = System.Array.Empty<string>();

        public BoonRuleId Rule => this.rule;

        public float RulePrimary => this.rulePrimary;

        public float RuleSecondary => this.ruleSecondary;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public BoonKind Kind => BoonKind.Relic;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public bool RequiresMetaUnlock => this.requiresMetaUnlock;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        public IReadOnlyList<BuildTag> LeanToward => this.leanToward ?? System.Array.Empty<BuildTag>();

        public IReadOnlyList<BuildTag> Drop => this.drop ?? System.Array.Empty<BuildTag>();

        public bool CanApply(IRunHost host)
        {
            if (host == null || !host.TryGet<IRelicInventory>(out var inventory))
            {
                return false;
            }

            return !inventory.Owns(this)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host)
                && BoonOfferRules.Allows(
                    host,
                    this,
                    0,
                    this.weaponFilter,
                    null,
                    this.requiresVerb,
                    this.excludedIds);
        }

        public void Apply(IRunHost host)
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

        public void OnAcquired(IRunHost host)
        {
            if (host == null)
            {
                return;
            }

            EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
            if (this.rule != BoonRuleId.None && host.TryGet<IBoonRules>(out var rules))
            {
                rules.Grant(this.rule, this.rulePrimary, this.ruleSecondary);
            }

            this.ArmDraftDirection(host);
        }

        private void ArmDraftDirection(IRunHost host)
        {
            if (this.leanToward == null || this.leanToward.Length == 0)
            {
                return;
            }

            if (host.TryGet<IDraftSympathy>(out var sympathy))
            {
                sympathy.Arm(this.leanToward, this.drop);
            }
        }
    }
}
