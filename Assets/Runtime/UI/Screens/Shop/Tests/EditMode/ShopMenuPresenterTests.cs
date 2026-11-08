using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Shop
{
    public class ShopMenuPresenterTests
    {
        [Test]
        public void Open_ShowsStockAndGold()
        {
            var view = new FakeView();
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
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
                new System.Random(3));

            presenter.Initialize();
            presenter.Open();

            Assert.IsTrue(presenter.IsOpen);
            Assert.IsTrue(view.IsVisible);
            Assert.AreEqual(4, view.LastStock.Count);
            Assert.AreEqual(60, view.LastGold);
            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(wallet);
        }

        [Test]
        public void Leave_ClosesWithoutSpending()
        {
            var view = new FakeView();
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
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
                new System.Random(3),
                () => closeCount++);

            presenter.Initialize();
            presenter.Open();
            view.RaiseLeave();

            Assert.IsFalse(presenter.IsOpen);
            Assert.AreEqual(60, wallet.Balance);
            Assert.AreEqual(1, closeCount);
            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(wallet);
        }

        [Test]
        public void Buy_SpendsGoldAndMarksSold()
        {
            var view = new FakeView();
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(100);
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
                new System.Random(1));

            presenter.Initialize();
            presenter.Open();
            var price = view.LastStock[0].Price;
            view.RaiseItem(0);

            Assert.IsTrue(presenter.IsOpen);
            Assert.AreEqual(100 - price, wallet.Balance);
            Assert.IsTrue(view.LastStock[0].IsSold);
            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(wallet);
        }

        private static ShopStockPool CreateStockPool(params OfferingDefinition[] offerings)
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
            return pool;
        }

        private static OfferingDefinition CreateOffering(string displayName)
        {
            var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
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

        private sealed class FakeHost : IOfferingHost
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
