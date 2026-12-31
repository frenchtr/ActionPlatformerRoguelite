using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon
{
    /// <summary>
    /// Weapons owner over the equipped Weapon on a body.
    /// </summary>
    public sealed class WeaponsOwner : IWeapons
    {
        private readonly WeaponModule weapon;

        public WeaponsOwner(WeaponModule weapon)
        {
            this.weapon = weapon;
        }

        public IEquippedWeapon Equipped => this.weapon;

        public bool UsesBow => this.weapon != null && this.weapon.UsesBow;

        public static IWeapons FromRoot(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            var weapon = root.GetComponent<WeaponModule>()
                ?? root.GetComponentInChildren<WeaponModule>(true);
            return weapon != null ? new WeaponsOwner(weapon) : null;
        }
    }
}
