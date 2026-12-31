using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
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
        /// Equipped signature ability. Empty saves read back as <see cref="SignatureAbilityIds.Pulse"/>.
        /// </summary>
        string EquippedSignatureAbilityId { get; }

        /// <summary>
        /// Persists the equipped signature ability. An empty id is stored as the signature pulse.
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
