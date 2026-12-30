using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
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
    public sealed class ShopStockLedgerTests
    {
        [Test]
        public void GetOrCreate_DrawsOnce_ReusesSameStockIncludingSold()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    return new List<ShopStockItem>
                    {
                        new(FakeOffering("A"), 10),
                        new(FakeOffering("B"), 20),
                    };
                }

                var first = ledger.GetOrCreate("Shop_A", Draw);
                Assert.AreEqual(1, drawCount);
                Assert.AreEqual(2, first.Count);

                first[0].MarkSold();

                var second = ledger.GetOrCreate("Shop_A", Draw);
                Assert.AreEqual(1, drawCount);
                Assert.AreSame(first, second);
                Assert.IsTrue(second[0].IsSold);
                Assert.IsFalse(second[1].IsSold);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
            }
        }

        [Test]
        public void GetOrCreate_DifferentShopIds_DrawIndependently()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    return new List<ShopStockItem> { new(FakeOffering($"Item{drawCount}"), 10) };
                }

                var a = ledger.GetOrCreate("Shop_A", Draw);
                var b = ledger.GetOrCreate("Shop_B", Draw);

                Assert.AreEqual(2, drawCount);
                Assert.AreNotSame(a, b);
                Assert.AreEqual("Item1", a[0].Choice.DisplayName);
                Assert.AreEqual("Item2", b[0].Choice.DisplayName);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
            }
        }

        [Test]
        public void Clear_AllowsRedrawOnNextGetOrCreate()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    return new List<ShopStockItem> { new(FakeOffering("X"), 5) };
                }

                ledger.GetOrCreate("Shop", Draw);
                ledger.Clear();
                ledger.GetOrCreate("Shop", Draw);
                Assert.AreEqual(2, drawCount);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
            }
        }

        [Test]
        public void GetOrCreate_EmptyDraw_IsNotCached()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    if (drawCount == 1)
                    {
                        return System.Array.Empty<ShopStockItem>();
                    }

                    return new List<ShopStockItem> { new(FakeOffering("Recovered"), 5) };
                }

                var first = ledger.GetOrCreate("Shop", Draw);
                Assert.AreEqual(0, first.Count);
                Assert.AreEqual(1, drawCount);

                var second = ledger.GetOrCreate("Shop", Draw);
                Assert.AreEqual(1, second.Count);
                Assert.AreEqual(2, drawCount);
                Assert.AreEqual("Recovered", second[0].Choice.DisplayName);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
            }
        }

        [Test]
        public void ClearByShopId_OnlyRemovesThatEntry()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    return new List<ShopStockItem> { new(FakeOffering($"Item{drawCount}"), 5) };
                }

                ledger.GetOrCreate("Shop_A", Draw);
                ledger.GetOrCreate("Shop_B", Draw);
                Assert.IsTrue(ledger.Clear("Shop_A"));
                Assert.IsFalse(ledger.Clear("Shop_A"));

                var redrawA = ledger.GetOrCreate("Shop_A", Draw);
                var keepB = ledger.GetOrCreate("Shop_B", Draw);
                Assert.AreEqual(3, drawCount);
                Assert.AreEqual("Item3", redrawA[0].Choice.DisplayName);
                Assert.AreEqual("Item2", keepB[0].Choice.DisplayName);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
            }
        }

        private static OfferingChoice FakeOffering(string name)
        {
            return OfferingChoice.FromBoon(new NamedBoon(name));
        }

        private sealed class NamedBoon : IBoon
        {
            public NamedBoon(string displayName)
            {
                this.Id = displayName;
                this.DisplayName = displayName;
            }

            public string Id { get; }

            public string DisplayName { get; }

            public string Description => this.DisplayName;

            public Sprite Icon => null;

            public BoonKind Kind => BoonKind.StatUpgrade;

            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

            public bool CanApply(IRunHost host) => true;

            public void Apply(IRunHost host)
            {
            }
        }
    }
}
