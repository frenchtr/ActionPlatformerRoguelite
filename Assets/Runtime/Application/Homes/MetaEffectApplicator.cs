using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Homes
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
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health health)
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
                        if (health != null)
                        {
                            new EffectsGrants().Apply(
                                upgrade.Effects,
                                EffectHosts.ForHealth(health),
                                upgrade);
                        }

                        break;
                    case MetaUpgradeEffectType.UnlockRelic:
                    case MetaUpgradeEffectType.AdditionalOfferingRerolls:
                        break;
                }
            }
        }
    }
}
