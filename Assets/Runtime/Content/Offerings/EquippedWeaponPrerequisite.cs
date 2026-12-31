using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Offerings
{
    [CreateAssetMenu(
        fileName = "EquippedWeaponPrerequisite",
        menuName = "Action Platformer/Offerings/Prerequisites/Equipped Weapon")]
    public sealed class EquippedWeaponPrerequisite : OfferingPrerequisite
    {
        [SerializeField]
        private StartingWeaponDefinition weapon;

        public override bool IsMet(IRunHost host)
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
