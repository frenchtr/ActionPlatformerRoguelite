using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog;
using TravisRFrench.Signals;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Event
{
    public sealed class EventNpcInteractableTests
    {
        [Test]
        public void TryClear_PublishesOneClear_ForThatRoom()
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
                Assert.That(suppressGold, Is.False);
                Assert.That(suppressFanfare, Is.False);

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

        [Test]
        public void OpenDialog_DoesNotClear_ChoiceClearsOnce()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(npc.IsCleared, Is.False);
                Assert.That(clears, Is.EqualTo(0));
                Assert.That(dialog.IsOpen, Is.True);
                Assert.That(gate.IsLocked, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f));
                Assert.That(
                    dialog.OpenLine,
                    Is.EqualTo(
                        "Careful, traveler. The dark here is hungry, and I have only the one light left to burn. Tell me what you carry, and I'll trade you something for it."));
                Assert.That(dialog.OpenOptions.Count, Is.EqualTo(3));
                Assert.That(dialog.OpenOptions[0], Is.EqualTo("I carry a grudge."));
                Assert.That(dialog.OpenOptions[1], Is.EqualTo("I carry a wound."));
                Assert.That(dialog.OpenOptions[2], Is.EqualTo("I carry nothing at all."));

                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(dialog.IsOpen, Is.False);
                Assert.That(gate.IsLocked, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f));

                Assert.That(dialog.TryChoose(1), Is.False);
                Assert.That(npc.TryOpenDialog(), Is.False);
                Assert.That(clears, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        private static UIRoot CreateBoundRoot(
            Dictionary<UILayerId, UILayer> layers,
            UIService service,
            TimeClock clock,
            GameplayInputGate gate)
        {
            var go = new GameObject("UIRoot", typeof(UIRoot));
            var root = go.GetComponent<UIRoot>();
            var controller = new UIController(layers, clock, gate);
            SetField(root, "controller", controller);
            service.Initialize(root);
            return root;
        }

        private static EventDialogScreen CreateDialog(UIService service)
        {
            var go = new GameObject("EventDialog", typeof(RectTransform));
            go.SetActive(false);
            var view = go.AddComponent<EventDialogView>();
            var screen = go.AddComponent<EventDialogScreen>();
            SetField(screen, "view", view);
            SetField(screen, "uiService", service);
            SetField(typeof(UIScreen), screen, "pausesGameplay", true);
            return screen;
        }

        private static Dictionary<UILayerId, UILayer> CreateLayers()
        {
            var map = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in System.Enum.GetValues(typeof(UILayerId)))
            {
                var go = new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                map[id] = layer;
            }

            return map;
        }

        private static void DestroyLayers(Dictionary<UILayerId, UILayer> layers)
        {
            foreach (var layer in layers.Values)
            {
                if (layer != null)
                {
                    Object.DestroyImmediate(layer.gameObject);
                }
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            SetField(target.GetType(), target, fieldName, value);
        }

        private static void SetField(System.Type type, object target, string fieldName, object value)
        {
            while (type != null)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }

                type = type.BaseType;
            }

            Assert.Fail($"Missing field {fieldName}.");
        }
    }
}
