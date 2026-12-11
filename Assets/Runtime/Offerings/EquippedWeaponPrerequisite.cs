using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "EquippedWeaponPrerequisite",
        menuName = "Action Platformer/Offerings/Prerequisites/Equipped Weapon")]
    public sealed class EquippedWeaponPrerequisite : OfferingPrerequisite
    {
        [SerializeField]
        private StartingWeaponDefinition weapon;

        public override bool IsMet(IOfferingHost host)
        {
            if (host == null || this.weapon == null)
            {
                return false;
            }

            return host.TryGet<IEquippedWeapon>(out var equipped)
                && equipped.Id == this.weapon.Id;
        }
    }
}
