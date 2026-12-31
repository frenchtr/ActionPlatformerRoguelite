using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class MetaProgressionServiceTests
    {
        private string tempPath;

        [SetUp]
        public void SetUp()
        {
            this.tempPath = Path.Combine(Path.GetTempPath(), $"meta-progress-tests-{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(this.tempPath))
            {
                File.Delete(this.tempPath);
            }
        }

        [Test]
        public void TryPurchase_SpendsMarksOwnedAndPersists()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = CreateUpgrade("starting-gold", MetaUpgradeEffectType.StartingGold, 15, 25);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(50);

            Assert.That(service.TryPurchase(upgrade), Is.True);
            Assert.That(service.Owns("starting-gold"), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(35));
            Assert.That(service.TryPurchase(upgrade), Is.False);

            service.Dispose();

            var reloaded = CreateService(wallet, upgrade);
            reloaded.Initialize(new MetaProgressFileStore(this.tempPath));
            Assert.That(reloaded.Owns("starting-gold"), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(35));
            reloaded.Dispose();
        }

        [Test]
        public void ApplyOwnedUpgrades_SeedsGoldAndRaisesMaxHp()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var goldUpgrade = CreateUpgrade("starting-gold", MetaUpgradeEffectType.StartingGold, 15, 25);
            var hpUpgrade = CreateUpgrade("iron-constitution", MetaUpgradeEffectType.StartingMaxHp, 20, 20);
            var service = CreateService(wallet, goldUpgrade, hpUpgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(100);
            Assert.That(service.TryPurchase(goldUpgrade), Is.True);
            Assert.That(service.TryPurchase(hpUpgrade), Is.True);

            var gold = new GoldWallet();
            var owner = new FakeHasHealth();
            var health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health(
                owner,
                new SignalBus(),
                100f);
            owner.Health = health;

            service.CreateEffectApplicator().ApplyOwnedUpgrades(gold, health);

            Assert.That(gold.Balance, Is.EqualTo(25));
            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(120f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(hpUpgrade));
            Assert.That(health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            health.Reset();
            Assert.That(health.Current.Value, Is.EqualTo(120f).Within(0.001f));

            health.Dispose();
            service.Dispose();
        }

        [Test]
        public void RelicProvider_ExcludesGatedRelicUntilUnlocked()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var relic = CreateRelic("long-breath", requiresMetaUnlock: true);
            var unlock = CreateUpgrade("unlock-long-breath", MetaUpgradeEffectType.UnlockRelic, 30, 0, relic);
            var service = CreateService(wallet, unlock);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(100);

            var inventory = new RelicInventory();
            var host = new FakeHost(inventory);
            var provider = ScriptableObject.CreateInstance<RelicBoonProvider>();
            SetField(provider, "relics", new[] { relic });
            SetField(provider, "metaProgression", service);

            var into = new List<IBoon>();
            provider.CollectBoons(host, into);
            Assert.That(into, Is.Empty);

            Assert.That(service.TryPurchase(unlock), Is.True);
            into.Clear();
            provider.CollectBoons(host, into);
            Assert.That(into.Count, Is.EqualTo(1));
            Assert.That(into[0], Is.SameAs(relic));

            service.Dispose();
        }

        [Test]
        public void Banking_Add_PersistsBalanceViaService()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var service = CreateService(wallet);
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            wallet.Add(7);
            service.Dispose();

            var reloadedWallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var reloaded = CreateService(reloadedWallet);
            reloaded.Initialize(new MetaProgressFileStore(this.tempPath));
            Assert.That(reloadedWallet.Balance, Is.EqualTo(7));
            reloaded.Dispose();
        }

        [Test]
        public void ClearOwnedUpgrades_RemovesOwnershipAndPersists()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = CreateUpgrade("starting-gold", MetaUpgradeEffectType.StartingGold, 15, 25);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(50);
            Assert.That(service.TryPurchase(upgrade), Is.True);
            Assert.That(service.Owns("starting-gold"), Is.True);

            service.ClearOwnedUpgrades();
            Assert.That(service.Owns("starting-gold"), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(35));

            service.Dispose();

            var reloaded = CreateService(wallet, upgrade);
            reloaded.Initialize(new MetaProgressFileStore(this.tempPath));
            Assert.That(reloaded.Owns("starting-gold"), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(35));
            reloaded.Dispose();
        }

        [Test]
        public void GetAdditionalOfferingRerolls_SumsOwnedAmounts()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var first = CreateUpgrade("offering-reroll", MetaUpgradeEffectType.AdditionalOfferingRerolls, 30, 1);
            var second = CreateUpgrade("offering-reroll-plus", MetaUpgradeEffectType.AdditionalOfferingRerolls, 40, 2);
            var service = CreateService(wallet, first, second);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(100);

            Assert.That(service.GetAdditionalOfferingRerollsPerOffering(), Is.EqualTo(0));

            Assert.That(service.TryPurchase(first), Is.True);
            Assert.That(service.GetAdditionalOfferingRerollsPerOffering(), Is.EqualTo(1));

            Assert.That(service.TryPurchase(second), Is.True);
            Assert.That(service.GetAdditionalOfferingRerollsPerOffering(), Is.EqualTo(3));

            var gold = new GoldWallet();
            service.CreateEffectApplicator().ApplyOwnedUpgrades(gold, null);
            Assert.That(gold.Balance, Is.EqualTo(0));
            service.Dispose();
        }

        [Test]
        public void TryGrant_AddsOwnershipWithoutSpending()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = CreateUpgrade("starting-gold", MetaUpgradeEffectType.StartingGold, 15, 25);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(50);

            Assert.That(service.TryGrant(upgrade), Is.True);
            Assert.That(service.Owns("starting-gold"), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(50));
            Assert.That(service.TryGrant(upgrade), Is.False);

            service.Dispose();
        }

        private static MetaProgressionService CreateService(
            MetaCurrencyWallet wallet,
            params MetaUpgradeDefinition[] upgrades)
        {
            var service = ScriptableObject.CreateInstance<MetaProgressionService>();
            SetField(service, "wallet", wallet);
            SetField(service, "upgrades", upgrades);
            return service;
        }

        private static MetaUpgradeDefinition CreateUpgrade(
            string id,
            MetaUpgradeEffectType effectType,
            int cost,
            int amount,
            RelicDefinition relic = null)
        {
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.name = id;
            SetField(upgrade, "id", id);
            SetField(upgrade, "displayName", id);
            SetField(upgrade, "description", id);
            SetField(upgrade, "cost", cost);
            SetField(upgrade, "effectType", effectType);
            SetField(upgrade, "amount", amount);
            SetField(upgrade, "relic", relic);
            if (effectType == MetaUpgradeEffectType.StartingMaxHp)
            {
                var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
                SetField(modify, "statTarget", EffectStatTarget.MaximumHealth);
                SetField(modify, "mode", ModifierStackingMode.Additive);
                SetField(modify, "value", (float)amount);
                SetField(upgrade, "effects", new EffectTemplate[] { modify });
            }

            return upgrade;
        }

        private static RelicDefinition CreateRelic(string id, bool requiresMetaUnlock)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            SetField(relic, "requiresMetaUnlock", requiresMetaUnlock);
            return relic;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;

            public FakeHost(IRelicInventory inventory)
            {
                this.inventory = inventory;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
