using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shop
{
    public class ShopLegendaryStockTests
    {
        [Test]
        public void Draw_OmitsLegendaries_AndPricesTheRank()
        {
            var common = Relic("common", BoonRarity.Common, 0);
            var legendary = Relic("legend", BoonRarity.Legendary, 1);
            var provider = ScriptableObject.CreateInstance<RelicBoonProvider>();
            Set(provider, "relics", new[] { common, legendary });
            var source = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            Set(source, "providers", new ScriptableObject[] { provider });
            var prices = AssetDatabase.LoadAssetAtPath<ShopPriceTable>("Assets/Runtime/Content/Shop/Shop Price Table.asset");
            var pool = ScriptableObject.CreateInstance<ShopStockPool>();
            Set(pool, "sourcePool", source);
            Set(pool, "priceTable", prices);
            Set(pool, "stockCount", 4);
            Set(pool, "restocksPerSlot", 1);

            var stock = pool.Draw(new Host(new RelicInventory()), new System.Random(3));

            Assert.That(stock.Count, Is.EqualTo(1));
            Assert.That(stock[0].Choice.Boon.Rarity, Is.EqualTo(BoonRarity.Common));
            Assert.That(stock[0].Price, Is.EqualTo(25));
            Assert.That(prices.GetPrice(OfferingChoice.FromBoon(legendary, 1), 1), Is.EqualTo(60));
            Assert.That(prices.GetPrice(OfferingChoice.FromBoon(Relic("rare", BoonRarity.Rare, 4), 2), 2), Is.EqualTo(120));

            Object.DestroyImmediate(pool);
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(provider);
            Object.DestroyImmediate(common);
            Object.DestroyImmediate(legendary);
        }

        private static RelicDefinition Relic(string id, BoonRarity rarity, int cap)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            Set(relic, "id", id);
            Set(relic, "rarity", rarity);
            Set(relic, "maxStacks", cap);
            return relic;
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class Host : IRunHost
        {
            private readonly IRelicInventory inventory;

            public Host(IRelicInventory inventory)
            {
                this.inventory = inventory;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inventoryCapability)
                {
                    capability = inventoryCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
