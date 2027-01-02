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

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class EnvironmentDoorSealTests
    {
        private const string DoorPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Doors/Door.prefab";

        private ScriptableSignalBus bus;
        private GameObject playerGo;
        private ISignalBus previousBus;

        [SetUp]
        public void SetUp()
        {
            this.previousBus = SignalBusAccess.Current;
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            SignalBusAccess.Current = this.bus;
            this.playerGo = new GameObject("TestPlayer");
            this.playerGo.tag = "Player";
            var capsule = this.playerGo.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            SignalBusAccess.Current = this.previousBus;

            if (this.playerGo != null)
            {
                Object.DestroyImmediate(this.playerGo);
            }

            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
            }
        }

        [Test]
        public void Gate_ResolvesEnvironmentDoors_WhenLegacyDoorsAreUnassigned()
        {
            var gateGo = CreateEnvironmentGate("WestPassage", new Vector3(40f, 0f, 0f), out var gate);

            try
            {
                Assert.That(gate.WestDoor, Is.Null);
                Assert.That(gate.EastDoor, Is.Null);
                Assert.That(gate.WestLockable, Is.Not.Null);
                Assert.That(gate.EastLockable, Is.Not.Null);
                Assert.That(gate.WestLockable, Is.InstanceOf<EnvironmentDoorLock>());
                Assert.That(gate.EastLockable, Is.InstanceOf<EnvironmentDoorLock>());
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void PrepareAirlock_SealsEnvironmentEastDoor()
        {
            var gateGo = CreateEnvironmentGate("WestPassage", new Vector3(40f, 0f, 0f), out var gate);

            try
            {
                gate.PrepareAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void PrepareAirlock_LeavesHubFacingDoorOpen_WhenPassageDoorNamesAreReversed()
        {
            var gateGo = CreateEnvironmentGate(
                "EastPassage",
                new Vector3(62.5f, 0f, 0f),
                out var gate,
                westDoorName: "DoorEast",
                eastDoorName: "DoorWest",
                westLocalX: -7.5f,
                eastLocalX: 7.44f);

            try
            {
                gate.PrepareAirlock();

                var west = gate.WestLockable as Component;
                var east = gate.EastLockable as Component;
                Assert.That(west, Is.Not.Null);
                Assert.That(east, Is.Not.Null);
                Assert.That(west.transform.position.x, Is.LessThan(east.transform.position.x));
                Assert.That(gate.WestLockable.IsLocked, Is.False, "The Home-facing passage door must stay open.");
                Assert.That(gate.EastLockable.IsLocked, Is.True, "The far passage door stays sealed until the throat.");
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void Unlock_OpensDoor_WhenPlayerOccupiedWhileLocked()
        {
            var gateGo = CreateEnvironmentGate("EastPassage", new Vector3(62.5f, 0f, 0f), out var gate);

            try
            {
                var east = gate.EastLockable as Component;
                Assert.That(east, Is.Not.Null);
                InvokePrivate(east.GetComponent<EnvironmentDoor>(), "Awake");
                gate.PrepareAirlock();

                var trigger = east.GetComponent<OpenOnTriggerBehaviour>();
                var openable = east.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.OpenableBehaviour>();
                InvokePrivate(trigger, "OnEntered", this.playerGo.GetComponent<Collider>());

                Assert.That(trigger.IsLocked, Is.True);
                Assert.That(trigger.HasOccupants, Is.True);
                Assert.That(openable.IsClosed, Is.True);

                gate.EastLockable.Unlock();

                Assert.That(trigger.IsLocked, Is.False);
                Assert.That(openable.IsClosed, Is.False, "Unlocking must open a door the player is already standing in.");
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void Entrance_StaysOpen_UntilPlayerClearsDoorWestThreshold()
        {
            this.playerGo.transform.position = new Vector3(80.4f, 0f, 0f);
            Physics.SyncTransforms();

            var gateGo = CreateEnvironmentGate("WestPassage", new Vector3(40f, 0f, 0f), out var gate);
            var roomGo = CreateEnvironmentRoom("TeachingHorde", new Vector3(80f, 0f, 0f), out var room);

            try
            {
                LevelModule.LinkAdjacent(gate.LevelModule, room.LevelModule);
                using var seal = new RoomEntranceSeal(this.bus);

                ((ISignalBus)this.bus).Publish(new RoomEnteredSignal { Room = room });

                Assert.That(RoomPassages.HasClearedEntranceThreshold(room), Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.False);
                Assert.That(RoomPassages.RoomEntranceLock(room).IsLocked, Is.False);

                this.playerGo.transform.position = new Vector3(81.4f, 0f, 0f);
                Physics.SyncTransforms();
                seal.Tick();

                Assert.That(RoomPassages.HasClearedEntranceThreshold(room), Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
                Assert.That(RoomPassages.RoomEntranceLock(room).IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        private static GameObject CreateEnvironmentRoom(string name, Vector3 position, out RoomComponent room)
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
            InstantiateDoor(doors.transform, "DoorWest", Vector3.zero);
            InstantiateDoor(doors.transform, "DoorEast", new Vector3(40f, 0f, 0f));

            room = root.AddComponent<RoomComponent>();
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "signalBus", SignalBusAccess.Current);

            root.SetActive(true);
            InvokePrivate(room, "OnEnable");
            return root;
        }

        private static GameObject CreateEnvironmentGate(
            string name,
            Vector3 position,
            out Gate gate,
            string westDoorName = "DoorWest",
            string eastDoorName = "DoorEast",
            float westLocalX = -9f,
            float eastLocalX = 9f)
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
            InstantiateDoor(doors.transform, westDoorName, new Vector3(westLocalX, 0f, 0f));
            InstantiateDoor(doors.transform, eastDoorName, new Vector3(eastLocalX, 0f, 0f));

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

            var door = instance.GetComponent<EnvironmentDoor>();
            Assert.That(door, Is.Not.Null);
            Assert.That(instance.GetComponent<OpenOnTriggerBehaviour>(), Is.Not.Null);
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

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, args.Length == 0 ? null : args);
        }
    }
}
