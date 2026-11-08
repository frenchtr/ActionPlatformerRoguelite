using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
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
        private float amount = 10f;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public OfferingKind Kind => OfferingKind.WeaponUpgrade;

        public bool CanOffer(IOfferingHost host)
        {
            return host != null && host.TryGet<IWeaponLoadout>(out _);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IWeaponLoadout>(out var loadout))
            {
                return;
            }

            if (loadout.Damage is not Stat damage)
            {
                return;
            }

            damage.Base += this.amount;
        }
    }
}
