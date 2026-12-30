using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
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
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health health)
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
                            upgrade.InvokeEffects(new EffectSituation(health, upgrade));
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
