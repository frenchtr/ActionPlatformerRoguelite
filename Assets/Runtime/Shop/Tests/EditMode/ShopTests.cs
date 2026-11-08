using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shop
{
    public class ShopTests
    {
        [Test]
        public void TryBuy_WhenAffordable_SpendsGoldAndAppliesOffering()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(50);

            var signalBus = new SignalBus();
            var recipient = new FakeHasHealth();
            var health = new Health(recipient, signalBus, 100f);
            recipient.Health = health;
            health.TakeDamage(null, 40f, null);

            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var host = new FakeHost(recipient);
            var shop = new ShopVisit(
                wallet,
                host,
                new List<ShopStockItem> { new(offering, 20) });

            var before = health.Current.Value;
            Assert.IsTrue(shop.TryBuy(0));
            Assert.AreEqual(30, wallet.Balance);
            Assert.IsTrue(shop.Stock[0].IsSold);
            Assert.Greater(health.Current.Value, before);

            health.Dispose();
            Object.DestroyImmediate(wallet);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void TryBuy_WhenUnaffordable_DoesNotApply()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(5);

            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { new(offering, 20) });

            Assert.IsFalse(shop.TryBuy(0));
            Assert.AreEqual(5, wallet.Balance);
            Assert.IsFalse(shop.Stock[0].IsSold);

            Object.DestroyImmediate(wallet);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void LeaveWithoutBuying_LeavesGoldUnchanged()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(40);
            var offering = CreateOffering("Mending", OfferingEffectType.Heal, 25f);
            var shop = new ShopVisit(
                wallet,
                new FakeHost(new FakeHasHealth()),
                new List<ShopStockItem> { new(offering, 20) });

            Assert.AreEqual(40, shop.GoldBalance);
            Assert.IsFalse(shop.Stock[0].IsSold);

            Object.DestroyImmediate(wallet);
            Object.DestroyImmediate(offering);
        }

        private static OfferingDefinition CreateOffering(string displayName, OfferingEffectType type, float amount)
        {
            var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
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
