using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shop
{
    public sealed class ShopRoomIdsTests
    {
        [Test]
        public void Assign_StampsDistinctIdsForEachChainIndex()
        {
            var first = CreateRoom(RoomType.Shop, "Shop");
            var second = CreateRoom(RoomType.Shop, "Shop");
            try
            {
                ShopRoomIds.Assign(first, 4);
                ShopRoomIds.Assign(second, 12);

                Assert.AreEqual(RoomType.Shop, first.RoomType);
                Assert.AreEqual("Shop_4", first.RoomId);
                Assert.AreEqual(RoomType.Shop, second.RoomType);
                Assert.AreEqual("Shop_12", second.RoomId);
                Assert.AreEqual("Shop_4", ShopRoomIds.ForChainIndex(4));
                Assert.AreEqual("Shop_12", ShopRoomIds.ForChainIndex(12));
            }
            finally
            {
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
            }
        }

        [Test]
        public void Assign_LeavesNonShopRoomsUnchanged()
        {
            var room = CreateRoom(RoomType.Horde, "Horde_01");
            try
            {
                ShopRoomIds.Assign(room, 4);

                Assert.AreEqual(RoomType.Horde, room.RoomType);
                Assert.AreEqual("Horde_01", room.RoomId);
            }
            finally
            {
                Object.DestroyImmediate(room.gameObject);
            }
        }

        [Test]
        public void Assign_NullRoom_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => ShopRoomIds.Assign(null, 4));
        }

        [Test]
        public void AssignedIds_DrawOnceEach_AndReuseStockForTheSameShop()
        {
            var first = CreateRoom(RoomType.Shop, "Shop");
            var second = CreateRoom(RoomType.Shop, "Shop");
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            var drawCount = 0;
            try
            {
                ShopRoomIds.Assign(first, 4);
                ShopRoomIds.Assign(second, 12);

                IReadOnlyList<ShopStockItem> Draw()
                {
                    drawCount++;
                    return new List<ShopStockItem> { new(OfferingChoice.FromBoon(new NamedBoon($"Item{drawCount}")), 10) };
                }

                var stockA = ledger.GetOrCreate(first.RoomId, Draw);
                stockA[0].MarkSold();
                var stockB = ledger.GetOrCreate(second.RoomId, Draw);
                var againA = ledger.GetOrCreate(first.RoomId, Draw);

                Assert.AreEqual(2, drawCount);
                Assert.AreSame(stockA, againA);
                Assert.AreNotSame(stockA, stockB);
                Assert.IsTrue(againA[0].IsSold);
                Assert.IsFalse(stockB[0].IsSold);
                Assert.AreEqual("Item1", againA[0].Choice.DisplayName);
                Assert.AreEqual("Item2", stockB[0].Choice.DisplayName);
            }
            finally
            {
                Object.DestroyImmediate(ledger);
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
            }
        }

        private static RoomModule CreateRoom(RoomType type, string roomId)
        {
            var root = new GameObject(roomId);
            var room = root.AddComponent<RoomModule>();
            room.Configure(type, roomId);
            return room;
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
