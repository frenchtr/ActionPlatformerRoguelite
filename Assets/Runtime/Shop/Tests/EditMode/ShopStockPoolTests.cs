using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEngine;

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
                Assert.IsNotNull(stock[i].Offering);
                Assert.AreEqual(30, stock[i].Price);
                Assert.IsFalse(stock[i].IsSold);
            }

            Object.DestroyImmediate(pool);
            foreach (var offering in offerings)
            {
                Object.DestroyImmediate(offering);
            }
        }

        private static ShopStockPool CreateStockPool(
            OfferingDefinition[] offerings,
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
            Assert.IsNotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private sealed class FakeHost : IOfferingHost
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
