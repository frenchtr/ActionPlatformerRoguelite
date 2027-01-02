using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Homes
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

        /// <summary>
        /// Equipped Ability. Empty, unknown, and retired saves read back as <see cref="SignatureAbilityIds.Default"/>.
        /// </summary>
        string EquippedSignatureAbilityId { get; }

        /// <summary>
        /// Persists the equipped Ability. An empty or retired id is stored as the default Loadout Ability.
        /// Does not clear owned upgrades.
        /// </summary>
        void EquipSignatureAbility(string abilityId);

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
