using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Event
{
    public sealed class EventNpcInteractableTests
    {
        [Test]
        public void TryClear_PublishesOneSuppressedClear_ForThatRoom()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                npc.GetType()
                    .GetField("signalBus", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(npc, bus);

                var clears = 0;
                string roomId = null;
                var suppressGold = false;
                var suppressFanfare = false;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(signal =>
                {
                    clears++;
                    roomId = signal.RoomId;
                    suppressGold = signal.SuppressGoldReward;
                    suppressFanfare = signal.SuppressClearFanfare;
                });

                Assert.That(npc.TryClear(), Is.True);
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(roomId, Is.EqualTo("Event_8"));
                Assert.That(suppressGold, Is.True);
                Assert.That(suppressFanfare, Is.True);

                Assert.That(npc.TryClear(), Is.False);
                Assert.That(clears, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void TryClear_WithoutRoom_DoesNotPublish()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var npcObject = new GameObject("EventNpc");
            try
            {
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                npc.GetType()
                    .GetField("signalBus", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(npc, bus);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryClear(), Is.False);
                Assert.That(npc.IsCleared, Is.False);
                Assert.That(clears, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(npcObject);
                Object.DestroyImmediate(bus);
            }
        }
    }
}
