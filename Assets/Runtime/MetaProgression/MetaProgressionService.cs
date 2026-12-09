using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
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
        private string equippedSignatureAbilityId = SignatureAbilityIds.Pulse;

        public string EquippedSignatureAbilityId =>
            string.IsNullOrEmpty(this.equippedSignatureAbilityId)
                ? SignatureAbilityIds.Pulse
                : this.equippedSignatureAbilityId;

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

            this.equippedSignatureAbilityId = SignatureAbilityIds.Normalize(data.equippedSignatureAbilityId);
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

        public int GetAdditionalOfferingRerollsPerOffering()
        {
            if (this.upgrades == null)
            {
                return 0;
            }

            var total = 0;
            for (var i = 0; i < this.upgrades.Length; i++)
            {
                var upgrade = this.upgrades[i];
                if (upgrade == null
                    || upgrade.EffectType != MetaUpgradeEffectType.AdditionalOfferingRerolls
                    || !this.Owns(upgrade.Id)
                    || upgrade.Amount <= 0)
                {
                    continue;
                }

                total += upgrade.Amount;
            }

            return total;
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

        public bool TryGrant(MetaUpgradeDefinition upgrade)
        {
            if (upgrade == null || this.Owns(upgrade.Id))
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

        public void EquipSignatureAbility(string abilityId)
        {
            var next = SignatureAbilityIds.Normalize(abilityId);
            if (string.Equals(this.EquippedSignatureAbilityId, next, StringComparison.Ordinal))
            {
                return;
            }

            this.equippedSignatureAbilityId = next;
            this.Save();
        }

        public IMetaEffectApplicator CreateEffectApplicator()
        {
            return new MetaEffectApplicator(this.upgrades, this.Owns);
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
                equippedSignatureAbilityId = this.EquippedSignatureAbilityId,
            });
        }

        private void OnWalletBalanceChanged()
        {
            this.Save();
        }
    }
}
