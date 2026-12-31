using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon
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
