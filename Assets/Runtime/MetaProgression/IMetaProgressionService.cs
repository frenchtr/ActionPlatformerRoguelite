using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    public interface IMetaProgressionService
    {
        IReadOnlyList<MetaUpgradeDefinition> Upgrades { get; }

        bool Owns(string upgradeId);

        bool IsRelicUnlocked(RelicDefinition relic);

        /// <summary>
        /// Extra rerolls per offering per draft granted by owned upgrades. The offerings policy adds this to its base.
        /// </summary>
        int GetAdditionalOfferingRerollsPerOffering();

        bool TryPurchase(MetaUpgradeDefinition upgrade);

        bool TryGrant(MetaUpgradeDefinition upgrade);

        void ClearOwnedUpgrades();

        IMetaEffectApplicator CreateEffectApplicator();

        void Save();

        IReadOnlyList<StartingWeaponDefinition> StartingWeapons { get; }

        /// <summary>
        /// Weapon id stamped onto the next run. An empty or unknown save falls back to the first catalog entry.
        /// </summary>
        string EquippedStartingWeaponId { get; }

        bool TryEquipStartingWeapon(string weaponId);
    }
}
