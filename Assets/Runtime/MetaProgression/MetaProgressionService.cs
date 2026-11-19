using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Meta Progression Service")]
    public sealed class MetaProgressionService : ScriptableObject, IMetaProgressionService
    {
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private MetaUpgradeDefinition[] upgrades = Array.Empty<MetaUpgradeDefinition>();

        private readonly HashSet<string> ownedUpgradeIds = new(StringComparer.Ordinal);
        private IMetaProgressStore store;
        private bool isInitialized;

        public IReadOnlyList<MetaUpgradeDefinition> Upgrades => this.upgrades;

        public MetaCurrencyWallet Wallet => this.wallet;

        public void Initialize(IMetaProgressStore storeOverride = null)
        {
            if (this.isInitialized)
            {
                this.Dispose();
            }

            this.store = storeOverride ?? new MetaProgressFileStore();
            this.ownedUpgradeIds.Clear();

            var data = this.store.Load() ?? new MetaProgressData();
            if (this.wallet != null)
            {
                this.wallet.SetBalanceSilent(data.balance);
                this.wallet.BalanceChanged -= this.OnWalletBalanceChanged;
                this.wallet.BalanceChanged += this.OnWalletBalanceChanged;
            }

            if (data.ownedUpgradeIds != null)
            {
                for (var i = 0; i < data.ownedUpgradeIds.Length; i++)
                {
                    var id = data.ownedUpgradeIds[i];
                    if (!string.IsNullOrEmpty(id))
                    {
                        this.ownedUpgradeIds.Add(id);
                    }
                }
            }

            this.isInitialized = true;
        }

        public void Dispose()
        {
            if (this.wallet != null)
            {
                this.wallet.BalanceChanged -= this.OnWalletBalanceChanged;
            }

            this.isInitialized = false;
            this.store = null;
        }

        public bool Owns(string upgradeId)
        {
            return !string.IsNullOrEmpty(upgradeId) && this.ownedUpgradeIds.Contains(upgradeId);
        }

        public bool IsRelicUnlocked(RelicDefinition relic)
        {
            if (relic == null || !relic.RequiresMetaUnlock)
            {
                return true;
            }

            if (this.upgrades == null)
            {
                return false;
            }

            for (var i = 0; i < this.upgrades.Length; i++)
            {
                var upgrade = this.upgrades[i];
                if (upgrade == null
                    || upgrade.EffectType != MetaUpgradeEffectType.UnlockRelic
                    || upgrade.Relic != relic)
                {
                    continue;
                }

                if (this.Owns(upgrade.Id))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryPurchase(MetaUpgradeDefinition upgrade)
        {
            if (upgrade == null || this.wallet == null)
            {
                return false;
            }

            if (this.Owns(upgrade.Id))
            {
                return false;
            }

            if (!this.wallet.TrySpend(upgrade.Cost))
            {
                return false;
            }

            this.ownedUpgradeIds.Add(upgrade.Id);
            this.Save();
            return true;
        }

        public void ClearOwnedUpgrades()
        {
            if (this.ownedUpgradeIds.Count == 0)
            {
                return;
            }

            this.ownedUpgradeIds.Clear();
            this.Save();
        }

        public void ApplyOwnedUpgrades(
            IGoldWallet gold,
            global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health health)
        {
            if (this.upgrades == null)
            {
                return;
            }

            for (var i = 0; i < this.upgrades.Length; i++)
            {
                var upgrade = this.upgrades[i];
                if (upgrade == null || !this.Owns(upgrade.Id))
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
                            health.Maximum.Base += upgrade.Amount;
                            health.Heal(upgrade, upgrade.Amount);
                        }

                        break;
                    case MetaUpgradeEffectType.UnlockRelic:
                        break;
                }
            }
        }

        public void Save()
        {
            if (this.store == null)
            {
                return;
            }

            var owned = new string[this.ownedUpgradeIds.Count];
            this.ownedUpgradeIds.CopyTo(owned);

            this.store.Save(new MetaProgressData
            {
                balance = this.wallet != null ? this.wallet.Balance : 0,
                ownedUpgradeIds = owned,
            });
        }

        private void OnWalletBalanceChanged()
        {
            this.Save();
        }
    }
}
