using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shops.ShopMenu
{
    public class ShopMenuPresenterTests
    {
        [Test]
        public void Open_ShowsStockAndGold()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(60);
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(3), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");

            Assert.IsTrue(presenter.IsOpen);
            Assert.IsTrue(view.IsVisible);
            Assert.AreEqual(4, view.LastStock.Count);
            Assert.AreEqual(60, view.LastGold);
            presenter.Dispose();
        }

        [Test]
        public void Leave_ClosesWithoutSpending()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(60);
            var closeCount = 0;
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(3),
                onCloseRequested: () => closeCount++, rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            view.RaiseLeave();

            Assert.IsFalse(presenter.IsOpen);
            Assert.AreEqual(60, wallet.Balance);
            Assert.AreEqual(1, closeCount);
            presenter.Dispose();
        }

        [Test]
        public void Buy_SpendsGoldAndRestocksTheSlot()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            var price = view.LastStock[0].Price;
            var bought = view.LastStock[0].Title;
            var kept = new[]
            {
                view.LastStock[1].Title,
                view.LastStock[2].Title,
                view.LastStock[3].Title,
            };

            Assert.IsTrue(presenter.TryBuy(0));

            Assert.IsTrue(presenter.IsOpen);
            Assert.AreEqual(100 - price, wallet.Balance);
            Assert.IsFalse(view.LastStock[0].IsSold);
            Assert.AreNotEqual(bought, view.LastStock[0].Title);
            Assert.AreNotEqual(kept[0], view.LastStock[0].Title);
            Assert.AreNotEqual(kept[1], view.LastStock[0].Title);
            Assert.AreNotEqual(kept[2], view.LastStock[0].Title);
            Assert.AreEqual(kept[0], view.LastStock[1].Title);
            Assert.AreEqual(kept[1], view.LastStock[2].Title);
            Assert.AreEqual(kept[2], view.LastStock[3].Title);
            presenter.Dispose();
        }

        [Test]
        public void Buy_Again_RestocksAgain()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            view.RaiseItem(0);
            var firstReplacement = view.LastStock[0].Title;
            var replacementPrice = view.LastStock[0].Price;
            var goldAfterFirst = wallet.Balance;
            var kept = new[]
            {
                view.LastStock[1].Title,
                view.LastStock[2].Title,
                view.LastStock[3].Title,
            };

            view.RaiseItem(0);

            Assert.AreEqual(goldAfterFirst - replacementPrice, wallet.Balance);
            Assert.IsFalse(view.LastStock[0].IsSold);
            Assert.AreNotEqual(firstReplacement, view.LastStock[0].Title);
            Assert.AreNotEqual(kept[0], view.LastStock[0].Title);
            Assert.AreNotEqual(kept[1], view.LastStock[0].Title);
            Assert.AreNotEqual(kept[2], view.LastStock[0].Title);
            Assert.AreEqual(kept[0], view.LastStock[1].Title);
            Assert.AreEqual(kept[1], view.LastStock[2].Title);
            Assert.AreEqual(kept[2], view.LastStock[3].Title);
            presenter.Dispose();
        }

        [Test]
        public void Buy_WithOneRestockCharge_SecondPurchaseStaysSold()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"));
            SetField(pool, "restocksPerSlot", 1);
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            view.RaiseItem(0);
            var replacement = view.LastStock[0].Title;
            var replacementPrice = view.LastStock[0].Price;
            var goldAfterFirst = wallet.Balance;

            view.RaiseItem(0);

            Assert.AreEqual(goldAfterFirst - replacementPrice, wallet.Balance);
            Assert.IsTrue(view.LastStock[0].IsSold);
            Assert.AreEqual(replacement, view.LastStock[0].Title);
            presenter.Dispose();
        }

        [Test]
        public void Buy_WhenUnaffordable_DoesNotRestock()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            var title = view.LastStock[0].Title;
            view.RaiseItem(0);

            Assert.AreEqual(0, wallet.Balance);
            Assert.IsFalse(view.LastStock[0].IsSold);
            Assert.AreEqual(title, view.LastStock[0].Title);
            presenter.Dispose();
        }

        [Test]
        public void Buy_WithNoRestockCharges_MarksSold()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"));
            SetField(pool, "restocksPerSlot", 0);
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            var title = view.LastStock[0].Title;
            view.RaiseItem(0);

            Assert.IsTrue(view.LastStock[0].IsSold);
            Assert.AreEqual(title, view.LastStock[0].Title);
            presenter.Dispose();
        }

        [Test]
        public void ReopenSameShop_KeepsRestockedSlot_DoesNotRedrawShelf()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(200);
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"));
            var host = new FakeHost(new FakeHasHealth());
            var random = new System.Random(1);

            var first = new ShopMenuPresenter(view, pool, wallet, host, ledger, random, rewards: CreateRewards());
            first.Initialize();
            first.Open("Shop_A");
            view.RaiseItem(0);
            Assert.IsFalse(view.LastStock[0].IsSold);
            var restocked = new[]
            {
                view.LastStock[0].Title,
                view.LastStock[1].Title,
                view.LastStock[2].Title,
                view.LastStock[3].Title,
            };
            first.Dispose();

            var second = new ShopMenuPresenter(view, pool, wallet, host, ledger, new System.Random(99), rewards: CreateRewards());
            second.Initialize();
            second.Open("Shop_A");

            Assert.IsFalse(view.LastStock[0].IsSold);
            Assert.AreEqual(restocked[0], view.LastStock[0].Title);
            Assert.AreEqual(restocked[1], view.LastStock[1].Title);
            Assert.AreEqual(restocked[2], view.LastStock[2].Title);
            Assert.AreEqual(restocked[3], view.LastStock[3].Title);

            second.Dispose();
            UnityEngine.Object.DestroyImmediate(ledger);
        }

        [Test]
        public void DifferentShopIds_KeepIndependentStock()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(500);
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var pool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"));
            var host = new FakeHost(new FakeHasHealth());

            var shopA = new ShopMenuPresenter(view, pool, wallet, host, ledger, new System.Random(1), rewards: CreateRewards());
            shopA.Initialize();
            shopA.Open("Shop_A");
            view.RaiseItem(0);
            var shopATitles = new[]
            {
                view.LastStock[0].Title,
                view.LastStock[1].Title,
                view.LastStock[2].Title,
                view.LastStock[3].Title,
            };
            shopA.Dispose();

            var shopB = new ShopMenuPresenter(view, pool, wallet, host, ledger, new System.Random(2), rewards: CreateRewards());
            shopB.Initialize();
            shopB.Open("Shop_B");
            Assert.IsFalse(view.LastStock[0].IsSold);
            shopB.Dispose();

            var shopAAgain = new ShopMenuPresenter(view, pool, wallet, host, ledger, new System.Random(3), rewards: CreateRewards());
            shopAAgain.Initialize();
            shopAAgain.Open("Shop_A");
            Assert.IsFalse(view.LastStock[0].IsSold);
            Assert.AreEqual(shopATitles[0], view.LastStock[0].Title);
            Assert.AreEqual(shopATitles[1], view.LastStock[1].Title);
            Assert.AreEqual(shopATitles[2], view.LastStock[2].Title);
            Assert.AreEqual(shopATitles[3], view.LastStock[3].Title);
            shopAAgain.Dispose();

            UnityEngine.Object.DestroyImmediate(ledger);
        }


        [Test]
        public void Buy_PublishesShopSourcedOfferingTaken()
        {
            var view = new FakeView();
            var wallet = new GoldWallet();
            wallet.Add(100);
            var bus = new SignalBus();
            BoonGrantedSignal? taken = null;
            bus.Subscribe<BoonGrantedSignal>(signal => taken = signal);
            var pool = CreateStockPool(
                CreateBoon("A"),
                CreateBoon("B"),
                CreateBoon("C"),
                CreateBoon("D"));
            var presenter = new ShopMenuPresenter(
                view,
                pool,
                wallet,
                new FakeHost(new FakeHasHealth()),
                random: new System.Random(1),
                signalBus: bus, rewards: CreateRewards());

            presenter.Initialize();
            presenter.Open("Shop");
            var title = view.LastStock[0].Title;
            view.RaiseItem(0);

            Assert.IsTrue(taken.HasValue);
            Assert.AreEqual(title, taken.Value.Id);
            Assert.AreEqual(title, taken.Value.DisplayName);
            Assert.AreEqual(RunChoiceSource.Shop, taken.Value.Source);
            presenter.Dispose();
        }

        private static RewardService CreateRewards()
        {
            return ScriptableObject.CreateInstance<RewardService>();
        }

        private static MaxHealthBoon CreateBoon(string displayName)
        {
            var boon = ScriptableObject.CreateInstance<MaxHealthBoon>();
            boon.name = displayName;
            SetField(boon, "displayName", displayName);
            SetField(boon, "description", displayName);
            SetField(boon, "amount", 10f);
            return boon;
        }

        private static ShopStockPool CreateStockPool(params ScriptableObject[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", offerings);
            var source = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(source, "providers", new ScriptableObject[] { provider });
            var prices = ScriptableObject.CreateInstance<ShopPriceTable>();
            SetField(prices, "defaultPrice", 25);
            var pool = ScriptableObject.CreateInstance<ShopStockPool>();
            SetField(pool, "sourcePool", source);
            SetField(pool, "priceTable", prices);
            SetField(pool, "stockCount", 4);
            SetField(pool, "restocksPerSlot", ShopStockItem.UnlimitedRestocks);
            return pool;
        }

        private static HealOffering CreateOffering(string displayName)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", displayName);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            return offering;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }

        private sealed class FakeView : IShopMenuView
        {
            public event Action<int> ItemChosen;

            public event Action LeaveChosen;

            public bool IsVisible { get; private set; }

            public IReadOnlyList<ShopPresentation> LastStock { get; private set; } =
                Array.Empty<ShopPresentation>();

            public int LastGold { get; private set; }

            public void Show(IReadOnlyList<ShopPresentation> stock, int goldBalance)
            {
                this.LastStock = stock;
                this.LastGold = goldBalance;
                this.IsVisible = true;
            }

            public void Refresh(IReadOnlyList<ShopPresentation> stock, int goldBalance)
            {
                this.LastStock = stock;
                this.LastGold = goldBalance;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }

            public void RaiseItem(int index) => this.ItemChosen?.Invoke(index);

            public void RaiseLeave() => this.LeaveChosen?.Invoke();
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly FakeHasHealth hasHealth;

            public FakeHost(FakeHasHealth hasHealth)
            {
                this.hasHealth = hasHealth;
            }

            public bool TryGet<T>(out T service) where T : class
            {
                if (typeof(T).IsAssignableFrom(typeof(IHasHealth)))
                {
                    service = this.hasHealth as T;
                    return service != null;
                }

                service = null;
                return false;
            }
        }
    }
}
