using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class MetaShopPresenterTests
    {
        private string tempPath;

        [SetUp]
        public void SetUp()
        {
            this.tempPath = Path.Combine(Path.GetTempPath(), $"meta-shop-tests-{System.Guid.NewGuid():N}.json");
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
        public void Purchase_RefreshesOwnedAndBalance_WhenAffordable()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = CreateUpgrade("starting-gold", 15);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(20);

            var view = new FakeView();
            var presenter = new MetaShopPresenter(view, service, wallet);
            presenter.Initialize();

            Assert.That(view.LastBalance, Is.EqualTo(20));
            Assert.That(view.LastRows[0].CanAfford, Is.True);

            view.Click(upgrade.Id);

            Assert.That(service.Owns(upgrade.Id), Is.True);
            Assert.That(view.LastBalance, Is.EqualTo(5));
            Assert.That(view.LastRows[0].IsOwned, Is.True);
            Assert.That(view.LastRows[0].CanAfford, Is.False);

            presenter.Dispose();
            service.Dispose();
        }

        [Test]
        public void Purchase_DoesNothing_WhenBroke()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var upgrade = CreateUpgrade("starting-gold", 15);
            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));
            wallet.Add(5);

            var view = new FakeView();
            var presenter = new MetaShopPresenter(view, service, wallet);
            presenter.Initialize();

            view.Click(upgrade.Id);

            Assert.That(service.Owns(upgrade.Id), Is.False);
            Assert.That(view.LastBalance, Is.EqualTo(5));

            presenter.Dispose();
            service.Dispose();
        }

        [Test]
        public void Refresh_ExplainsANamedRelic()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "Long Breath";
            SetField(relic, "displayName", "Long Breath");
            SetField(relic, "description", "Reduce ability cooldown by 0.6s.");

            var upgrade = CreateUpgrade("unlock-long-breath", 30);
            SetField(upgrade, "displayName", "Unlock Long Breath");
            SetField(upgrade, "description", "Add Long Breath to the relic draft pool.");
            SetField(upgrade, "effectType", MetaUpgradeEffectType.UnlockRelic);
            SetField(upgrade, "relic", relic);

            var service = CreateService(wallet, upgrade);
            service.Initialize(new MetaProgressFileStore(this.tempPath));

            var view = new FakeView();
            var presenter = new MetaShopPresenter(view, service, wallet);
            presenter.Initialize();

            Assert.That(
                view.LastRows[0].Description,
                Is.EqualTo(
                    "Add Long Breath to the relic draft pool.\nReduce ability cooldown by 0.6s."));

            presenter.Dispose();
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

        private static MetaUpgradeDefinition CreateUpgrade(string id, int cost)
        {
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.name = id;
            SetField(upgrade, "id", id);
            SetField(upgrade, "displayName", id);
            SetField(upgrade, "description", id);
            SetField(upgrade, "cost", cost);
            SetField(upgrade, "effectType", MetaUpgradeEffectType.StartingGold);
            SetField(upgrade, "amount", 25);
            return upgrade;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeView : IMetaShopView
        {
            public event Action<string> PurchaseClicked;

            public event Action CloseClicked;

            public int LastBalance { get; private set; }

            public bool IsShown { get; private set; }

            public IReadOnlyList<MetaShopRowPresentation> LastRows { get; private set; } =
                Array.Empty<MetaShopRowPresentation>();

            public void Show()
            {
                this.IsShown = true;
            }

            public void Hide()
            {
                this.IsShown = false;
            }

            public void SetBalance(int balance)
            {
                this.LastBalance = balance;
            }

            public void SetRows(IReadOnlyList<MetaShopRowPresentation> rows)
            {
                this.LastRows = rows;
            }

            public void Click(string id)
            {
                this.PurchaseClicked?.Invoke(id);
            }
        }
    }
}
