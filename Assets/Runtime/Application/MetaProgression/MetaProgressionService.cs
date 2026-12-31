using System;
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
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Meta Progression Service")]
    public sealed class MetaProgressionService : ScriptableObject, IMetaProgressionService
    {
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private MetaUpgradeDefinition[] upgrades = Array.Empty<MetaUpgradeDefinition>();

        [SerializeField]
        private StartingWeaponCatalog startingWeapons;

        private readonly HashSet<string> ownedUpgradeIds = new(StringComparer.Ordinal);
        private IMetaProgressStore store;
        private bool isInitialized;
        private string equippedSignatureAbilityId = SignatureAbilityIds.Pulse;
        private string equippedWeaponId = string.Empty;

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
            this.equippedWeaponId = string.Empty;

            var data = this.store.Load() ?? new MetaProgressData();
            this.equippedWeaponId = this.CanonicalEquippedId(data.equippedWeaponId ?? string.Empty);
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

        public IReadOnlyList<StartingWeaponDefinition> StartingWeapons =>
            this.startingWeapons != null
                ? this.startingWeapons.Weapons
                : Array.Empty<StartingWeaponDefinition>();

        public string EquippedStartingWeaponId =>
            this.ContainsStartingWeapon(this.equippedWeaponId)
                ? this.equippedWeaponId
                : this.DefaultStartingWeaponId();

        private string CanonicalEquippedId(string weaponId)
        {
            if (this.ContainsStartingWeapon(weaponId))
            {
                return weaponId;
            }

            if (string.Equals(weaponId, "starter_weapon", StringComparison.Ordinal)
                && this.ContainsStartingWeapon("shortsword"))
            {
                return "shortsword";
            }

            if (string.Equals(weaponId, "placeholder_cleaver", StringComparison.Ordinal)
                && this.ContainsStartingWeapon("cleaver"))
            {
                return "cleaver";
            }

            return weaponId ?? string.Empty;
        }

        public StartingWeaponDefinition EquippedStartingWeapon
        {
            get
            {
                var id = this.EquippedStartingWeaponId;
                if (string.IsNullOrEmpty(id))
                {
                    return null;
                }

                var weapons = this.StartingWeapons;
                for (var i = 0; i < weapons.Count; i++)
                {
                    var weapon = weapons[i];
                    if (weapon != null && string.Equals(weapon.Id, id, StringComparison.Ordinal))
                    {
                        return weapon;
                    }
                }

                return null;
            }
        }

        public bool TryEquipStartingWeapon(string weaponId)
        {
            if (!this.ContainsStartingWeapon(weaponId))
            {
                return false;
            }

            if (string.Equals(this.equippedWeaponId, weaponId, StringComparison.Ordinal))
            {
                return true;
            }

            this.equippedWeaponId = weaponId;
            this.Save();
            return true;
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
                equippedWeaponId = this.equippedWeaponId ?? string.Empty,
            });
        }

        private bool ContainsStartingWeapon(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }

            var weapons = this.StartingWeapons;
            for (var i = 0; i < weapons.Count; i++)
            {
                var weapon = weapons[i];
                if (weapon != null && string.Equals(weapon.Id, weaponId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private string DefaultStartingWeaponId()
        {
            var weapons = this.StartingWeapons;
            for (var i = 0; i < weapons.Count; i++)
            {
                var weapon = weapons[i];
                if (weapon != null && !string.IsNullOrEmpty(weapon.Id))
                {
                    return weapon.Id;
                }
            }

            return string.Empty;
        }

        private void OnWalletBalanceChanged()
        {
            this.Save();
        }
    }
}
