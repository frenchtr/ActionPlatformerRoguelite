using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "AbilityCooldownUpgradeOffering",
        menuName = "Action Platformer/Offerings/Ability Cooldown Upgrade")]
    public sealed class AbilityCooldownUpgradeOffering : ScriptableObject, IOffering
    {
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
        private float amount = 0.5f;
        [SerializeField]
        private bool isUnique;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public OfferingKind Kind => OfferingKind.AbilityUpgrade;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IAbilityLoadout>(out _))
            {
                return false;
            }

            return UniqueOfferingRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IAbilityLoadout>(out var loadout))
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
            }
            else
            {
                var next = Mathf.Max(AbilityCasterModule.MinimumCooldownDuration, loadout.CooldownDuration - this.amount);
                loadout.SetCooldownDuration(next);
            }

            UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
        }
    }
}
