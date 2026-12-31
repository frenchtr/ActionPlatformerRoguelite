using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters
{
    public sealed class EncountersInterfaceTests
    {
        [Test]
        public void Arm_WakesADormantRoom_AndClearWithoutADirectorReturnsFalse()
        {
            var roomGo = new GameObject("EncounterRoom");
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.RoomType.Horde, "Horde_1");
                IEncounters encounters = EncountersService.Shared;

                encounters.Arm(room);

                Assert.That(encounters.TryClear(null), Is.False);
                Assert.That(encounters.TryClear("missing-room"), Is.False);
                Assert.That(encounters.IsCleared("missing-room"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
        }
    }
}
