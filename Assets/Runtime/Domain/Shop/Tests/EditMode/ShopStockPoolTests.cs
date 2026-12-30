using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shop
{
    public class ShopStockPoolTests
    {
        [Test]
        public void Draw_ReturnsRequestedStockCount_WithPrices()
        {
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
            };
            var pool = CreateStockPool(offerings, stockCount: 4, defaultPrice: 30);
            var host = new FakeHost();

            var stock = pool.Draw(host, new System.Random(7));

            Assert.AreEqual(4, stock.Count);
            for (var i = 0; i < stock.Count; i++)
            {
                Assert.IsNotNull(stock[i].Choice);
                Assert.AreEqual(30, stock[i].Price);
                Assert.IsFalse(stock[i].IsSold);
            }

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        [Test]
        public void Draw_StampsRestockChargesFromThePool()
        {
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
            };
            var pool = CreateStockPool(offerings, stockCount: 2, defaultPrice: 30);
            SetField(pool, "restocksPerSlot", 2);

            var stock = pool.Draw(new FakeHost(), new System.Random(1));

            Assert.AreEqual(2, stock.Count);
            Assert.AreEqual(2, stock[0].RestocksRemaining);
            Assert.AreEqual(2, stock[1].RestocksRemaining);
            Assert.IsFalse(stock[0].IsSold);

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        [Test]
        public void TryRestockSlot_ReplacesSoldSlotWithOfferingNotOnShelf()
        {
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
                CreateOffering("F"),
            };
            var pool = CreateStockPool(offerings, stockCount: 4, defaultPrice: 30);
            var host = new FakeHost();
            var stock = pool.Draw(host, new System.Random(4));
            var original = new OfferingChoice[stock.Count];
            for (var i = 0; i < stock.Count; i++)
            {
                original[i] = stock[i].Choice;
            }

            stock[0].MarkSold();
            Assert.IsTrue(pool.TryRestockSlot(stock[0], host, new System.Random(5), stock));
            Assert.IsFalse(stock[0].IsSold);
            Assert.AreEqual(0, stock[0].RestocksRemaining);
            Assert.AreEqual(30, stock[0].Price);
            for (var i = 0; i < original.Length; i++)
            {
                Assert.AreNotSame(original[i].Asset, stock[0].Choice.Asset);
            }

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        [Test]
        public void TryRestockSlot_Unlimited_RestocksAgainWithoutSpendingACharge()
        {
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
            };
            var pool = CreateStockPool(offerings, stockCount: 2, defaultPrice: 30);
            SetField(pool, "restocksPerSlot", ShopStockItem.UnlimitedRestocks);
            var host = new FakeHost();
            var stock = pool.Draw(host, new System.Random(2));
            Assert.AreEqual(ShopStockItem.UnlimitedRestocks, stock[0].RestocksRemaining);

            stock[0].MarkSold();
            Assert.IsTrue(pool.TryRestockSlot(stock[0], host, new System.Random(3), stock));
            Assert.IsFalse(stock[0].IsSold);
            Assert.AreEqual(ShopStockItem.UnlimitedRestocks, stock[0].RestocksRemaining);

            var firstReplacement = stock[0].Choice;
            stock[0].MarkSold();
            Assert.IsTrue(pool.TryRestockSlot(stock[0], host, new System.Random(4), stock));
            Assert.IsFalse(stock[0].IsSold);
            Assert.AreNotSame(firstReplacement.Asset, stock[0].Choice.Asset);
            Assert.AreEqual(ShopStockItem.UnlimitedRestocks, stock[0].RestocksRemaining);

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        [Test]
        public void TryRestockSlot_WhenDrawIsEmpty_KeepsTheCharge()
        {
            var pool = ScriptableObject.CreateInstance<ShopStockPool>();
            var prices = ScriptableObject.CreateInstance<ShopPriceTable>();
            SetField(pool, "priceTable", prices);
            var offering = CreateOffering("A");
            var item = new ShopStockItem(OfferingChoice.FromHeal(offering), 10, restocks: 1);
            item.MarkSold();

            Assert.IsFalse(pool.TryRestockSlot(item, new FakeHost(), new System.Random(1), new[] { item }));
            Assert.IsTrue(item.IsSold);
            Assert.AreEqual(1, item.RestocksRemaining);
            Assert.AreSame(offering, item.Choice.Heal);

            Object.DestroyImmediate(pool);
            Object.DestroyImmediate(prices);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void TryRestockSlot_WhenUnsoldOrOutOfCharges_DoesNothing()
        {
            var offerings = new[] { CreateOffering("A"), CreateOffering("B") };
            var pool = CreateStockPool(offerings, stockCount: 1, defaultPrice: 30);
            var host = new FakeHost();
            var stock = pool.Draw(host, new System.Random(1));
            var original = stock[0].Choice;

            Assert.IsFalse(pool.TryRestockSlot(stock[0], host, new System.Random(2), stock));
            Assert.AreSame(original, stock[0].Choice);
            Assert.AreEqual(1, stock[0].RestocksRemaining);

            stock[0].MarkSold();
            SetField(pool, "restocksPerSlot", 0);
            var spent = new ShopStockItem(original, 30, restocks: 0);
            spent.MarkSold();
            Assert.IsFalse(pool.TryRestockSlot(spent, host, new System.Random(3), stock));
            Assert.IsTrue(spent.IsSold);
            Assert.AreSame(original, spent.Choice);

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        private static ShopStockPool CreateStockPool(
            HealOffering[] offerings,
            int stockCount,
            int defaultPrice)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", offerings);

            var source = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(source, "providers", new ScriptableObject[] { provider });

            var prices = ScriptableObject.CreateInstance<ShopPriceTable>();
            SetField(prices, "defaultPrice", defaultPrice);

            var pool = ScriptableObject.CreateInstance<ShopStockPool>();
            SetField(pool, "sourcePool", source);
            SetField(pool, "priceTable", prices);
            SetField(pool, "stockCount", stockCount);
            SetField(pool, "restocksPerSlot", 1);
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
            Assert.IsNotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private sealed class FakeHost : IRunHost
        {
            public bool TryGet<T>(out T service) where T : class
            {
                if (typeof(T) == typeof(IHasHealth))
                {
                    service = new FakeHasHealth() as T;
                    return service != null;
                }

                service = null;
                return false;
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }
    }
}
