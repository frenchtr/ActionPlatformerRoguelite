using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Events
{
    public sealed class EventRoomIdsTests
    {
        [Test]
        public void Assign_StampsDistinctIdsForEachChainIndex()
        {
            var first = CreateRoom(RoomType.Event, "Event");
            var second = CreateRoom(RoomType.Event, "Event");
            try
            {
                EventRoomIds.Assign(first, 4);
                EventRoomIds.Assign(second, 12);

                Assert.AreEqual(RoomType.Event, first.RoomType);
                Assert.AreEqual("Event_4", first.RoomId);
                Assert.AreEqual(RoomType.Event, second.RoomType);
                Assert.AreEqual("Event_12", second.RoomId);
                Assert.AreEqual("Event_4", EventRoomIds.ForChainIndex(4));
                Assert.AreEqual("Event_12", EventRoomIds.ForChainIndex(12));
            }
            finally
            {
                Object.DestroyImmediate(first.gameObject);
                Object.DestroyImmediate(second.gameObject);
            }
        }

        [Test]
        public void Assign_LeavesNonEventRoomsUnchanged()
        {
            var room = CreateRoom(RoomType.Shop, "Shop");
            try
            {
                EventRoomIds.Assign(room, 4);

                Assert.AreEqual(RoomType.Shop, room.RoomType);
                Assert.AreEqual("Shop", room.RoomId);
            }
            finally
            {
                Object.DestroyImmediate(room.gameObject);
            }
        }

        [Test]
        public void Assign_NullRoom_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => EventRoomIds.Assign(null, 4));
        }

        private static RoomModule CreateRoom(RoomType type, string roomId)
        {
            var root = new GameObject(roomId);
            var room = root.AddComponent<RoomModule>();
            room.Configure(type, roomId);
            return room;
        }
    }
}
