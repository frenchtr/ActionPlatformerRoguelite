using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using RoomComponent = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class RoomExitSealTests
    {
        private ScriptableSignalBus bus;

        [SetUp]
        public void SetUp()
        {
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
        }

        [TearDown]
        public void TearDown()
        {
            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
            }
        }

        [Test]
        public void EastExit_StaysSealed_WhenNextGateRearms_UntilTheRoomIsCleared()
        {
            var roomGo = CreateRoom("Horde", Vector3.zero, this.bus, out var room);
            var gateGo = CreateGate("EastGate", new Vector3(40f, 0f, 0f), this.bus, out var gate);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                Assert.That(gate.WestLockable.IsLocked, Is.True, "Linking the east gate seals the exit.");

                gate.RearmAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.True, "Arming the next gate must not open an uncleared exit.");

                ((ISignalBus)this.bus).Publish(new RoomClearedSignal { RoomId = room.RoomId });

                Assert.That(gate.WestLockable.IsLocked, Is.False);

                gate.WestLockable.Lock(animate: false);
                gate.RearmAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.False, "A cleared room stays open when the gate rearms.");
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EastExit_StaysSealedThroughEliteFanfare_ThenOpens()
        {
            var roomGo = CreateRoom("Elite", Vector3.zero, this.bus, out var room);
            var gateGo = CreateGate("EastGate", new Vector3(40f, 0f, 0f), this.bus, out var gate);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
                Assert.That(gate.WestLockable.IsLocked, Is.True);

                ((ISignalBus)this.bus).Publish(new RoomClearedSignal
                {
                    RoomId = room.RoomId,
                    HoldExit = true,
                });

                Assert.That(gate.WestLockable.IsLocked, Is.True, "The next room must not open during the fanfare.");

                ((ISignalBus)this.bus).Publish(new ExitHoldReleasedSignal());

                Assert.That(gate.WestLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EastExit_OpensWhenTheBeatEndsDuringTheClear()
        {
            var roomGo = CreateRoom("Elite", Vector3.zero, this.bus, out var room);
            var gateGo = CreateGate("EastGate", new Vector3(40f, 0f, 0f), this.bus, out var gate);

            try
            {
                ((ISignalBus)this.bus).Subscribe<RoomClearedSignal>(_ =>
                    ((ISignalBus)this.bus).Publish(new ExitHoldReleasedSignal()));

                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                ((ISignalBus)this.bus).Publish(new RoomClearedSignal
                {
                    RoomId = room.RoomId,
                    HoldExit = true,
                });

                Assert.That(gate.WestLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EastExit_OfAShop_StaysOpen_WhenTheNextGateRearms()
        {
            var roomGo = CreateRoom("Shop", Vector3.zero, this.bus, out var room);
            var gateGo = CreateGate("EastGate", new Vector3(40f, 0f, 0f), this.bus, out var gate);
            room.Configure(RoomType.Shop);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                Assert.That(gate.WestLockable.IsLocked, Is.False);

                gate.WestLockable.Lock(animate: false);
                gate.RearmAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        private static GameObject CreateRoom(
            string name,
            Vector3 position,
            ScriptableSignalBus bus,
            out RoomComponent room)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-30f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(30f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            room = root.AddComponent<RoomComponent>();
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "signalBus", bus);

            root.SetActive(true);
            return root;
        }

        private static GameObject CreateGate(
            string name,
            Vector3 position,
            ScriptableSignalBus bus,
            out Gate gate)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-10f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(10f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var westDoor = CreateDoor(root.transform, "DoorWest", new Vector3(-9f, 0f, 0f), bus);
            var eastDoor = CreateDoor(root.transform, "DoorEast", new Vector3(9f, 0f, 0f), bus);

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);
            SetPrivate(gate, "westDoor", westDoor);
            SetPrivate(gate, "eastDoor", eastDoor);

            root.SetActive(true);
            return root;
        }

        private static Door CreateDoor(
            Transform parent,
            string name,
            Vector3 localPosition,
            ScriptableSignalBus bus)
        {
            var doorGo = new GameObject(name);
            doorGo.transform.SetParent(parent, false);
            doorGo.transform.localPosition = localPosition;

            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(doorGo.transform, false);

            var door = doorGo.AddComponent<Door>();
            SetPrivate(door, "leafTransform", leafGo.transform);
            SetPrivate(door, "signalBus", bus);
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
