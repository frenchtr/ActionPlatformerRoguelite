using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Weapons owner. Query and drive the equipped Weapon.
    /// </summary>
    public interface IWeapons
    {
        IEquippedWeapon Equipped { get; }

        bool UsesBow { get; }
    }
}
