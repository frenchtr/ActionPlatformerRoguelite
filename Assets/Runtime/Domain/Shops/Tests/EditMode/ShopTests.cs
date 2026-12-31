using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shops
{
    public class ShopTests
    {
        [Test]
        public void TryBuy_WhenAffordable_SpendsGoldAndRewardsAppliesOffering()
        {
            var wallet = new GoldWallet();
            wallet.Add(50);

            var signalBus = new SignalBus();
            var recipient = new FakeHasHealth();
            var health = new Health(recipient, signalBus, 100f);
            recipient.Health = health;
            health.TakeDamage(null, 40f, null);

            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var host = new FakeHost(recipient);
            var choice = OfferingChoice.FromHeal(offering);
            var shop = new ShopVisit(
                wallet,
                host,
                new List<ShopStockItem> { new(choice, 20) });
            var rewards = ScriptableObject.CreateInstance<RewardService>();

            var before = health.Current.Value;
            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(30, wallet.Balance);
            Assert.IsTrue(shop.Stock[0].IsSold);
            Assert.AreEqual(before, health.Current.Value);

            Assert.IsTrue(rewards.Grant(choice, host, RunChoiceSource.Shop, signalBus));
            Assert.Greater(health.Current.Value, before);

            health.Dispose();
            Object.DestroyImmediate(rewards);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void TryBuy_WhenUnaffordable_DoesNotApply()
        {
            var wallet = new GoldWallet();
            wallet.Add(5);

            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { new(OfferingChoice.FromHeal(offering), 20) });

            Assert.IsFalse(shop.TryBuy(0));
            Assert.AreEqual(5, wallet.Balance);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void TryBuy_AppliesShopPriceDiscount()
        {
            var wallet = new GoldWallet();
            wallet.Add(20);

            var scalars = new FakeRunRewardScalars();
            scalars.ShopPrice.AddModifier(
                new StatModifier(
                    new PriorityModifierGroup(0),
                    ModifierStackingMode.Additive,
                    -0.25f,
                    this));

            var offering = CreateOffering("Sale", OfferingEffectType.Heal, 5f);
            var host = new FakeHost(new FakeHasHealth(), scalars);
            var shop = new ShopVisit(
                wallet,
                host,
                new List<ShopStockItem> { new(OfferingChoice.FromHeal(offering), 20) });

            Assert.AreEqual(15, shop.GetPrice(0));
            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(5, wallet.Balance);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void ShopPricing_ClampsDeepDiscount()
        {
            Assert.AreEqual(2, ShopPricing.Apply(20, 0.05f));
            Assert.AreEqual(40, ShopPricing.Apply(20, 2.5f));
        }

        [Test]
        public void LeaveWithoutBuying_LeavesGoldUnchanged()
        {
            var wallet = new GoldWallet();
            wallet.Add(40);
            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { new(OfferingChoice.FromHeal(offering), 20) });

            Assert.AreEqual(40, shop.GoldBalance);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void TryRestock_ReplacesSoldOfferingAndSpendsCharge()
        {
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var replacement = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var item = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, restocks: 1);
            item.MarkSold();

            Assert.IsTrue(item.TryRestock(OfferingChoice.FromHeal(replacement), 15));
            Assert.IsFalse(item.IsSold);
            Assert.AreSame(replacement, item.Choice.Heal);
            Assert.AreEqual(15, item.Price);
            Assert.AreEqual(0, item.RestocksRemaining);
            Assert.IsFalse(item.TryRestock(OfferingChoice.FromHeal(bought), 20));

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(replacement);
        }

        [Test]
        public void TryRestock_WhenNotSoldOrOutOfCharges_DoesNothing()
        {
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var replacement = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var unsold = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, restocks: 1);
            var spent = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, restocks: 0);
            spent.MarkSold();

            Assert.IsFalse(unsold.TryRestock(OfferingChoice.FromHeal(replacement), 15));
            Assert.AreSame(bought, unsold.Choice.Heal);
            Assert.AreEqual(1, unsold.RestocksRemaining);
            Assert.IsFalse(spent.TryRestock(OfferingChoice.FromHeal(replacement), 15));
            Assert.IsTrue(spent.IsSold);
            Assert.AreEqual(0, spent.RestocksRemaining);

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(replacement);
        }

        [Test]
        public void TryBuy_WhenRestockSucceeds_ShowsTheReplacement()
        {
            var wallet = new GoldWallet();
            wallet.Add(50);
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var replacement = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var item = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, restocks: 1);
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { item },
                slot => slot.TryRestock(OfferingChoice.FromHeal(replacement), 15));

            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(30, wallet.Balance);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Assert.AreSame(replacement, shop.Stock[0].Choice.Heal);
            Assert.AreEqual(15, shop.GetPrice(0));
            Assert.AreEqual(0, shop.Stock[0].RestocksRemaining);

            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(15, wallet.Balance);
            Assert.IsTrue(shop.Stock[0].IsSold);
            Assert.AreSame(replacement, shop.Stock[0].Choice.Heal);

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(replacement);
        }

        [Test]
        public void TryBuy_WhenUnlimited_RestocksEveryPurchase()
        {
            var wallet = new GoldWallet();
            wallet.Add(80);
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var first = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var second = CreateOffering("Third Wind", OfferingEffectType.Heal, 10f);
            var item = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, ShopStockItem.UnlimitedRestocks);
            var purchases = 0;
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { item },
                slot =>
                {
                    purchases++;
                    slot.TryRestock(OfferingChoice.FromHeal(purchases == 1 ? first : second), 15);
                });

            Assert.IsTrue(shop.TryBuy(0));
            Assert.IsFalse(shop.Stock[0].IsSold);
            Assert.AreSame(first, shop.Stock[0].Choice.Heal);
            Assert.AreEqual(ShopStockItem.UnlimitedRestocks, shop.Stock[0].RestocksRemaining);

            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(45, wallet.Balance);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Assert.AreSame(second, shop.Stock[0].Choice.Heal);
            Assert.AreEqual(ShopStockItem.UnlimitedRestocks, shop.Stock[0].RestocksRemaining);

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void TryBuy_WhenRestockDrawFails_KeepsTheChargeForReopen()
        {
            var wallet = new GoldWallet();
            wallet.Add(50);
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var replacement = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var item = new ShopStockItem(OfferingChoice.FromHeal(bought), 20, restocks: 1);
            var attempts = 0;
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { item },
                slot =>
                {
                    attempts++;
                    if (attempts == 1)
                    {
                        return;
                    }

                    slot.TryRestock(OfferingChoice.FromHeal(replacement), 15);
                });

            Assert.IsTrue(shop.TryBuy(0));
            Assert.IsTrue(shop.Stock[0].IsSold);
            Assert.AreEqual(1, shop.Stock[0].RestocksRemaining);
            Assert.AreSame(bought, shop.Stock[0].Choice.Heal);

            shop.RestockSoldSlots();
            Assert.AreEqual(2, attempts);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Assert.AreSame(replacement, shop.Stock[0].Choice.Heal);
            Assert.AreEqual(0, shop.Stock[0].RestocksRemaining);

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(replacement);
        }

        [Test]
        public void TryBuy_WhenUnaffordable_DoesNotRestock()
        {
            var wallet = new GoldWallet();
            wallet.Add(5);
            var bought = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var replacement = CreateOffering("Second Wind", OfferingEffectType.Heal, 10f);
            var calls = 0;
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { new(OfferingChoice.FromHeal(bought), 20, restocks: 1) },
                _ => calls++);

            Assert.IsFalse(shop.TryBuy(0));
            Assert.AreEqual(0, calls);
            Assert.IsFalse(shop.Stock[0].IsSold);
            Assert.AreEqual(1, shop.Stock[0].RestocksRemaining);
            Assert.AreEqual(5, wallet.Balance);

            Object.DestroyImmediate(bought);
            Object.DestroyImmediate(replacement);
        }

        private static HealOffering CreateOffering(string displayName, OfferingEffectType type, float amount)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", $"{displayName} description");
            SetField(offering, "effectType", type);
            SetField(offering, "amount", amount);
            return offering;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeRunRewardScalars : IRunRewardScalars
        {
            public FakeRunRewardScalars()
            {
                this.ShopPrice = new Stat { Base = 1f };
                this.XpGain = new Stat { Base = 1f };
                this.GoldGain = new Stat { Base = 1f };
            }

            public IStat XpGain { get; }

            public IStat GoldGain { get; }

            public IStat ShopPrice { get; }

            public void Reset()
            {
                (this.ShopPrice as Stat)?.ClearModifiers();
            }
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly FakeHasHealth hasHealth;
            private readonly IRunRewardScalars scalars;

            public FakeHost(FakeHasHealth hasHealth, IRunRewardScalars scalars = null)
            {
                this.hasHealth = hasHealth;
                this.scalars = scalars;
            }

            public bool TryGet<T>(out T service) where T : class
            {
                if (typeof(T).IsAssignableFrom(typeof(IHasHealth)))
                {
                    service = this.hasHealth as T;
                    return service != null;
                }

                if (this.scalars is T scalarService)
                {
                    service = scalarService;
                    return true;
                }

                service = null;
                return false;
            }
        }
    }
}
