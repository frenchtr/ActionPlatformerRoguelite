using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "WeaponDamageUpgradeOffering",
        menuName = "Action Platformer/Offerings/Weapon Damage Upgrade")]
    public sealed class WeaponDamageUpgradeOffering : ScriptableObject, IOffering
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
        private float amount = 10f;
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

        public OfferingKind Kind => OfferingKind.WeaponUpgrade;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IWeaponLoadout>(out _))
            {
                return false;
            }

            return UniqueOfferingRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IWeaponLoadout>(out var loadout))
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
            }
            else
            {
                loadout.AddDamageBonus(this.amount);
            }

            UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
        }
    }
}
