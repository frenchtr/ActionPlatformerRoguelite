using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    public sealed class MetaEffectApplicator : IMetaEffectApplicator
    {
        private readonly Func<string, bool> ownsUpgrade;
        private readonly MetaUpgradeDefinition[] upgrades;

        public MetaEffectApplicator(
            MetaUpgradeDefinition[] upgrades,
            Func<string, bool> ownsUpgrade)
        {
            this.upgrades = upgrades ?? Array.Empty<MetaUpgradeDefinition>();
            this.ownsUpgrade = ownsUpgrade ?? throw new ArgumentNullException(nameof(ownsUpgrade));
        }

        public void ApplyOwnedUpgrades(
            IGoldWallet gold,
            global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health health)
        {
            for (var i = 0; i < this.upgrades.Length; i++)
            {
                var upgrade = this.upgrades[i];
                if (upgrade == null || !this.ownsUpgrade(upgrade.Id))
                {
                    continue;
                }

                switch (upgrade.EffectType)
                {
                    case MetaUpgradeEffectType.StartingGold:
                        gold?.Add(upgrade.Amount);
                        break;
                    case MetaUpgradeEffectType.StartingMaxHp:
                        if (health != null && health.Maximum is Stat maximum)
                        {
                            maximum.Base += upgrade.Amount;
                            health.Heal(upgrade, upgrade.Amount);
                        }

                        break;
                    case MetaUpgradeEffectType.UnlockRelic:
                        break;
                }
            }
        }
    }
}
