using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    public interface IMetaProgressionService
    {
        IReadOnlyList<MetaUpgradeDefinition> Upgrades { get; }

        bool Owns(string upgradeId);

        bool IsRelicUnlocked(RelicDefinition relic);

        bool TryPurchase(MetaUpgradeDefinition upgrade);

        void ClearOwnedUpgrades();

        void ApplyOwnedUpgrades(IGoldWallet gold, global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health health);

        void Save();
    }
}
