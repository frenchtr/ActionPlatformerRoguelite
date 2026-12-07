using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;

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
    }
}
