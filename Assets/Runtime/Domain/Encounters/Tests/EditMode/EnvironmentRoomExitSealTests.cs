using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using EnvironmentDoor = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Door;
using OpenOnTriggerBehaviour = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.OpenOnTriggerBehaviour;
using RoomComponent = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EnvironmentRoomExitSealTests
    {
        private const string DoorPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Doors/Door.prefab";

        private ScriptableSignalBus bus;
        private ISignalBus previousBus;

        [SetUp]
        public void SetUp()
        {
            this.previousBus = SignalBusAccess.Current;
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            SignalBusAccess.Current = this.bus;
        }

        [TearDown]
        public void TearDown()
        {
            SignalBusAccess.Current = this.previousBus;

            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
            }
        }

        [Test]
        public void HordeExit_SealsEnvironmentDoors_UntilTheRoomIsCleared()
        {
            var roomGo = CreateEnvironmentRoom("Horde", Vector3.zero, out var room);
            var gateGo = CreateEnvironmentGate("EastPassage", new Vector3(40f, 0f, 0f), out var gate);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                Assert.That(gate.WestLockable.IsLocked, Is.True, "Linking the east passage seals the exit.");
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.True, "The room DoorEast stays sealed too.");

                gate.RearmAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.True, "Arming the next passage must not open an uncleared exit.");
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.True);

                ((ISignalBus)this.bus).Publish(new RoomClearedSignal { RoomId = room.RoomId });

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EventExit_SealsUntilTheRoomIsCleared()
        {
            var roomGo = CreateEnvironmentRoom("Event", Vector3.zero, out var room);
            var gateGo = CreateEnvironmentGate("EastPassage", new Vector3(40f, 0f, 0f), out var gate);
            room.Configure(RoomType.Event);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                Assert.That(gate.WestLockable.IsLocked, Is.True);
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.True);

                ((ISignalBus)this.bus).Publish(new RoomClearedSignal { RoomId = room.RoomId });

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void ShopExit_StaysOpen()
        {
            var roomGo = CreateEnvironmentRoom("Shop", Vector3.zero, out var room);
            var gateGo = CreateEnvironmentGate("EastPassage", new Vector3(40f, 0f, 0f), out var gate);
            room.Configure(RoomType.Shop);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(RoomPassages.RoomExitLock(room).IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void LockedEnvironmentExit_ShowsHintWhileOccupied()
        {
            var roomGo = CreateEnvironmentRoom("Horde", Vector3.zero, out var room);
            var gateGo = CreateEnvironmentGate("EastPassage", new Vector3(40f, 0f, 0f), out var gate);
            var hints = new System.Collections.Generic.List<SealedGateHintSignal>();
            void OnHint(SealedGateHintSignal signal) => hints.Add(signal);
            ((ISignalBus)this.bus).Subscribe<SealedGateHintSignal>(OnHint);

            try
            {
                using var seal = new RoomExitSeal(this.bus);
                LevelModule.LinkAdjacent(room.LevelModule, gate.LevelModule);
                using var rules = new SealedGateHintRules(this.bus);
                hints.Clear();

                var occupancy = gate.WestLockable as Component;
                Assert.That(occupancy, Is.Not.Null);
                var trigger = occupancy.GetComponent<OpenOnTriggerBehaviour>();
                ((ISignalBus)this.bus).Publish(new DoorOccupancySignal
                {
                    Target = trigger,
                    Occupied = true,
                });

                Assert.That(hints, Has.Count.EqualTo(1));
                Assert.That(hints[0].Visible, Is.True);
            }
            finally
            {
                ((ISignalBus)this.bus).Unsubscribe<SealedGateHintSignal>(OnHint);
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        private GameObject CreateEnvironmentRoom(string name, Vector3 position, out RoomComponent room)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-30f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(30f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var doors = new GameObject("Doors");
            doors.transform.SetParent(root.transform, false);
            InstantiateDoor(doors.transform, "DoorWest", new Vector3(-20f, 0f, 0f));
            InstantiateDoor(doors.transform, "DoorEast", new Vector3(20f, 0f, 0f));

            room = root.AddComponent<RoomComponent>();
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "signalBus", this.bus);

            root.SetActive(true);
            InvokePrivate(room, "OnEnable");
            return root;
        }

        private static GameObject CreateEnvironmentGate(string name, Vector3 position, out Gate gate)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "PreviousRoom", new Vector3(-10f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "NextRoom", new Vector3(10f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var doors = new GameObject("Doors");
            doors.transform.SetParent(root.transform, false);
            InstantiateDoor(doors.transform, "DoorWest", new Vector3(-9f, 0f, 0f));
            InstantiateDoor(doors.transform, "DoorEast", new Vector3(9f, 0f, 0f));

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);

            root.SetActive(true);
            InvokePrivate(gate, "Awake");
            InvokePrivate(gate, "OnEnable");
            return root;
        }

        private static EnvironmentDoor InstantiateDoor(Transform parent, string name, Vector3 localPosition)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            Assert.That(prefab, Is.Not.Null, $"Missing door prefab at {DoorPrefabPath}");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            return instance.GetComponent<EnvironmentDoor>();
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

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }
    }
}
