using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
{
    /// <summary>
    /// Homes owner. Loadout, Keepsakes, Home Upgrades, and Unlocks.
    /// After Runs resets modules, Homes applies Loadout and Home Upgrades.
    /// </summary>
    public interface IHomes
    {
        string LoadoutWeaponId { get; }

        string LoadoutAbilityId { get; }

        int Keepsakes { get; }

        bool OwnsHomeUpgrade(string upgradeId);

        bool IsUnlocked(RelicDefinition keepsake);

        bool TryEquipLoadoutWeapon(string weaponId);

        bool TryEquipLoadoutAbility(string abilityId);

        void ApplyLoadoutAndUpgrades();
    }
}
