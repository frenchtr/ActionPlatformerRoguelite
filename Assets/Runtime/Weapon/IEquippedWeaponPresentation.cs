using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Visuals that follow the equipped weapon prefab. The swing pipeline stays on that prefab;
    /// this only changes what the knight is holding.
    /// </summary>
    public interface IEquippedWeaponPresentation
    {
        void Show(Transform player);

        void Restore();
    }
}
