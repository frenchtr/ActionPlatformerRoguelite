using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.SealedGateHint;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using RoomComponent = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class SealedGateHintRulesTests
    {
        private ScriptableSignalBus bus;
        private readonly List<SealedGateHintSignal> hints = new();
        private readonly List<GameObject> spawned = new();

        [SetUp]
        public void SetUp()
        {
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.hints.Clear();
            ((ISignalBus)this.bus).Subscribe<SealedGateHintSignal>(this.OnHint);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.bus != null)
            {
                ((ISignalBus)this.bus).Unsubscribe<SealedGateHintSignal>(this.OnHint);
                Object.DestroyImmediate(this.bus);
            }

            for (var i = 0; i < this.spawned.Count; i++)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();
        }

        [Test]
        public void LockedEastExit_ShowsWhileOccupied_HidesOnLeaveAndUnlock()
        {
            var roomGo = this.CreateRoom("Horde", Vector3.zero, out var room);
            var gateGo = this.CreateGate("EastGate", new Vector3(40f, 0f, 0f), out var gate);
            _ = roomGo;
            _ = gateGo;

            LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
            gate.WestDoor.Lock(animate: false);

            using var rules = new SealedGateHintRules(this.bus);
            this.hints.Clear();

            this.Occupy(gate.WestDoor, true);

            Assert.That(this.hints, Has.Count.EqualTo(1));
            Assert.That(this.hints[0].Visible, Is.True);
            Assert.That(this.hints[0].Source, Is.SameAs(gate.WestDoor));

            this.Occupy(gate.WestDoor, false);

            Assert.That(this.hints[this.hints.Count - 1].Visible, Is.False);
            Assert.That(this.hints[this.hints.Count - 1].Source, Is.SameAs(gate.WestDoor));

            this.Occupy(gate.WestDoor, true);
            Assert.That(this.hints[this.hints.Count - 1].Visible, Is.True);

            gate.WestDoor.Unlock();

            Assert.That(gate.WestDoor.IsLocked, Is.False);
            Assert.That(this.hints[this.hints.Count - 1].Visible, Is.False);
            Assert.That(this.hints[this.hints.Count - 1].Source, Is.SameAs(gate.WestDoor));
        }

        [Test]
        public void RoomCleared_WithHoldExit_HidesWhileTheDoorStaysLocked()
        {
            var roomGo = this.CreateRoom("Elite", Vector3.zero, out var room);
            var gateGo = this.CreateGate("EastGate", new Vector3(40f, 0f, 0f), out var gate);
            _ = roomGo;
            _ = gateGo;
            room.Configure(RoomType.Elite);

            LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
            gate.WestDoor.Lock(animate: false);

            using var rules = new SealedGateHintRules(this.bus);
            this.hints.Clear();
            this.Occupy(gate.WestDoor, true);
            Assert.That(this.hints[this.hints.Count - 1].Visible, Is.True);

            ((ISignalBus)this.bus).Publish(new RoomClearedSignal
            {
                RoomId = room.RoomId,
                HoldExit = true,
            });

            Assert.That(gate.WestDoor.IsLocked, Is.True, "HoldExit leaves the exit locked.");
            Assert.That(this.hints[this.hints.Count - 1].Visible, Is.False);
            Assert.That(this.hints[this.hints.Count - 1].Source, Is.SameAs(gate.WestDoor));
        }

        [Test]
        public void LockedDoorThatIsNotTheEastExit_DoesNotShow()
        {
            var roomGo = this.CreateRoom("Horde", Vector3.zero, out var room);
            var gateGo = this.CreateGate("EastGate", new Vector3(40f, 0f, 0f), out var gate);
            _ = roomGo;
            _ = gateGo;

            LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
            gate.EastDoor.Lock(animate: false);
            gate.WestDoor.Lock(animate: false);

            using var rules = new SealedGateHintRules(this.bus);
            this.hints.Clear();

            this.Occupy(gate.EastDoor, true);

            Assert.That(this.hints, Is.Empty);

            this.Occupy(gate.WestDoor, true);

            Assert.That(this.hints, Has.Count.EqualTo(1));
            Assert.That(this.hints[0].Visible, Is.True);
            Assert.That(this.hints[0].Source, Is.SameAs(gate.WestDoor));
        }

        [Test]
        public void ShopEastExit_DoesNotShow()
        {
            var roomGo = this.CreateRoom("Shop", Vector3.zero, out var room);
            var gateGo = this.CreateGate("EastGate", new Vector3(40f, 0f, 0f), out var gate);
            _ = roomGo;
            _ = gateGo;
            room.Configure(RoomType.Shop);

            LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
            gate.WestDoor.Lock(animate: false);

            using var rules = new SealedGateHintRules(this.bus);
            this.hints.Clear();
            this.Occupy(gate.WestDoor, true);

            Assert.That(this.hints, Is.Empty);
            Assert.That(gate.WestDoor.IsLocked, Is.True);
        }

        private void OnHint(SealedGateHintSignal signal)
        {
            this.hints.Add(signal);
        }

        private void Occupy(Door door, bool occupied)
        {
            ((ISignalBus)this.bus).Publish(new DoorOccupancySignal
            {
                Target = door,
                Occupied = occupied,
            });
        }

        private GameObject CreateRoom(string name, Vector3 position, out RoomComponent room)
        {
            var root = new GameObject(name);
            this.spawned.Add(root);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-30f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(30f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            room = root.AddComponent<RoomComponent>();
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "signalBus", this.bus);

            root.SetActive(true);
            return root;
        }

        private GameObject CreateGate(string name, Vector3 position, out Gate gate)
        {
            var root = new GameObject(name);
            this.spawned.Add(root);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-10f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(10f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var westDoor = CreateDoor(root.transform, "DoorWest", new Vector3(-9f, 0f, 0f));
            var eastDoor = CreateDoor(root.transform, "DoorEast", new Vector3(9f, 0f, 0f));

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);
            SetPrivate(gate, "westDoor", westDoor);
            SetPrivate(gate, "eastDoor", eastDoor);

            root.SetActive(true);
            return root;
        }

        private Door CreateDoor(Transform parent, string name, Vector3 localPosition)
        {
            var doorGo = new GameObject(name);
            doorGo.transform.SetParent(parent, false);
            doorGo.transform.localPosition = localPosition;

            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(doorGo.transform, false);

            var door = doorGo.AddComponent<Door>();
            SetPrivate(door, "leafTransform", leafGo.transform);
            SetPrivate(door, "signalBus", this.bus);
            return door;
        }

        private static Coupler CreateCoupler(
            Transform parent,
            string name,
            Vector3 localPosition,
            LevelModule module)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var coupler = go.AddComponent<Coupler>();
            coupler.SetModule(module);
            return coupler;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
