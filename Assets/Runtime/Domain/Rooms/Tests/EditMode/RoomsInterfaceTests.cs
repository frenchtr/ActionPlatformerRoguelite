using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Tests.EditMode
{
    public sealed class RoomsInterfaceTests
    {
        [Test]
        public void Catalog_FindsThePlayerRoomByIdentity()
        {
            var roomGo = new GameObject("IdentityRoom");
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(RoomType.Horde, "Horde_9");
                IRoomIdentity identity = room;

                Assert.That(identity.RoomId, Is.EqualTo("Horde_9"));
                Assert.That(identity.RoomType, Is.EqualTo(RoomType.Horde));
                Assert.That(RoomsCatalog.Shared.TryGetSpan(identity, out _, out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
        }
    }
}
