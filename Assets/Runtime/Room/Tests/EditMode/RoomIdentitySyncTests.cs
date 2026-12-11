using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Room
{
    public class RoomIdentitySyncTests
    {
        [Test]
        public void SyncRoomIdFromIdentity_PrefersShellRoomId()
        {
            var root = new GameObject("Shell");
            var room = root.AddComponent<RoomModule>();
            room.Configure(RoomType.Horde, "Horde_Synced");

            var directorGo = new GameObject("Director");
            directorGo.transform.SetParent(root.transform, false);
            var director = directorGo.AddComponent<RoomWaveDirector>();

            director.SyncRoomIdFromIdentity();

            Assert.That(director.RoomId, Is.EqualTo("Horde_Synced"));
            Assert.That(room, Is.InstanceOf<IRoomIdentity>());

            Object.DestroyImmediate(directorGo);
            Object.DestroyImmediate(root);
        }
    }
}
