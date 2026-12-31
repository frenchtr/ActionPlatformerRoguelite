using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEngine;
using RoomComponent = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class RoomEntranceSealTests
    {
        private ScriptableSignalBus bus;
        private GameObject playerGo;
        private bool previousAutoSyncTransforms;

        [SetUp]
        public void SetUp()
        {
            this.previousAutoSyncTransforms = Physics.autoSyncTransforms;
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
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
            Physics.autoSyncTransforms = this.previousAutoSyncTransforms;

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
        public void TrackRoom_DoesNotSealWestGate_WhenUnlinkedRoomOverlapsPlayerAtOrigin()
        {
            this.playerGo.transform.position = new Vector3(-4f, 0f, 0f);
            Physics.SyncTransforms();

            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate);
            var roomGo = CreateRoom("TeachingHorde", Vector3.zero, this.bus, out var room);

            try
            {
                Physics.SyncTransforms();

                using var seal = new RoomEntranceSeal(this.bus);

                // Move and link the room east of the gate (away from the player in the hub at x = -4).
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(room.LevelModule, gate.LevelModule);

                Assert.That(gate.EastLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void OnRoomLinksChanged_SealsWestGate_WhenPlayerIsInsideLinkedRoom()
        {
            this.playerGo.transform.position = Vector3.zero;
            Physics.SyncTransforms();

            var gateGo = CreateGate("WestGate", new Vector3(-100f, 0f, 0f), this.bus, out var gate);
            var roomGo = CreateRoom("Hub", Vector3.zero, this.bus, out var room);

            try
            {
                Physics.SyncTransforms();

                using var seal = new RoomEntranceSeal(this.bus);
                Assert.That(gate.EastLockable.IsLocked, Is.False);

                LevelModuleAlign.SnapAndLinkNextOntoPrevious(gate.LevelModule, room.LevelModule);

                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void OnRoomEntered_SealsWestGateEastDoor_WhenLinked()
        {
            this.playerGo.transform.position = new Vector3(-40f, 0f, 0f);
            Physics.SyncTransforms();

            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate);
            var roomGo = CreateRoom("TeachingHorde", new Vector3(80f, 0f, 0f), this.bus, out var room);

            try
            {
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(room.LevelModule, gate.LevelModule);
                using var seal = new RoomEntranceSeal(this.bus);

                Assert.That(gate.EastLockable.IsLocked, Is.False);

                ((ISignalBus)this.bus).Publish(new RoomEnteredSignal { Room = room });

                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void OnRoomEntered_DoesNotSealWestGateOnceLinked_WhenRoomWasUnlinkedAtOrigin()
        {
            this.playerGo.transform.position = Vector3.zero;
            Physics.SyncTransforms();

            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate);
            var roomGo = CreateRoom("TeachingHorde", Vector3.zero, this.bus, out var room);

            try
            {
                using var seal = new RoomEntranceSeal(this.bus);

                // Unlinked room at origin overlaps player and fires RoomEnteredSignal before snapping.
                ((ISignalBus)this.bus).Publish(new RoomEnteredSignal { Room = room });

                // Once snapped east of the gate and linked, the pre-link overlap must not lock DoorEast.
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(room.LevelModule, gate.LevelModule);
                Physics.SyncTransforms();

                Assert.That(gate.EastLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void IsPlayerInside_And_IsPlayerInThroat_WorkAfterSnapWithoutAutoSyncTransforms()
        {
            Physics.autoSyncTransforms = false;

            this.playerGo.transform.position = new Vector3(80f, 1f, 0f);
            Physics.SyncTransforms();

            var roomGo = CreateRoom("RoomAtOrigin", Vector3.zero, this.bus, out var room);
            var gateGo = CreateGate("GateAtOrigin", Vector3.zero, this.bus, out var gate);

            try
            {
                // Snap room so its center lands at x = 80 (previous coupler is at local x = -30).
                LevelModuleAlign.SnapPreviousOntoWorldPoint(room.LevelModule, new Vector3(50f, 0f, 0f));
                Assert.That(room.IsPlayerInside(), Is.True);

                // Snap gate so its center lands at x = 80 (previous coupler is at local x = -10).
                LevelModuleAlign.SnapPreviousOntoWorldPoint(gate.LevelModule, new Vector3(70f, 0f, 0f));
                Assert.That(gate.IsPlayerInThroat(), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
                Object.DestroyImmediate(roomGo);
            }
        }

        [Test]
        public void EnemyWithCharacterMovementController_DoesNotTriggerRoomEntryOrSealWestGate()
        {
            // Player is inside Gate (1) walking toward DoorEast (x = 49); enemy spawns inside TeachingHorde (x = 82).
            this.playerGo.transform.position = new Vector3(45f, 0f, 0f);
            Physics.SyncTransforms();

            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate);
            var roomGo = CreateRoom("TeachingHorde", new Vector3(80f, 0f, 0f), this.bus, out var room);
            var enemyGo = CreateEnemyWithMovementController("PatrolSlashEnemy", new Vector3(82f, 0f, 0f));
            var enterTrigger = roomGo.transform.Find("EnterTrigger").GetComponent<Trigger>();

            var playerEnteredCount = 0;
            var roomEnteredSignalCount = 0;
            room.PlayerEntered += _ => playerEnteredCount++;
            ((ISignalBus)this.bus).Subscribe<RoomEnteredSignal>(_ => roomEnteredSignalCount++);

            try
            {
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(room.LevelModule, gate.LevelModule);
                using var seal = new RoomEntranceSeal(this.bus);

                Physics.SyncTransforms();
                InvokePrivate(enterTrigger, "FixedUpdate");

                Assert.That(room.IsPlayerInside(), Is.False);
                Assert.That(playerEnteredCount, Is.EqualTo(0));
                Assert.That(roomEnteredSignalCount, Is.EqualTo(0));
                Assert.That(gate.EastLockable.IsLocked, Is.False);

                // Once the actual player walks through DoorEast into TeachingHorde, DoorEast seals behind them.
                this.playerGo.transform.position = new Vector3(52f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(enterTrigger, "FixedUpdate");

                Assert.That(room.IsPlayerInside(), Is.True);
                Assert.That(playerEnteredCount, Is.EqualTo(1));
                Assert.That(roomEnteredSignalCount, Is.EqualTo(1));
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        private static GameObject CreateEnemyWithMovementController(string name, Vector3 position)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var movementType = typeof(RoomComponent).Assembly.GetType(
                "TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.CharacterMovementController");
            Assert.That(movementType, Is.Not.Null, "CharacterMovementController type not found.");
            root.AddComponent(movementType);

            // Disable KCC motor in EditMode so OnEnable does not invoke DontDestroyOnLoad.
            foreach (var behaviour in root.GetComponents<Behaviour>())
            {
                if (behaviour.GetType().Name == "KinematicCharacterMotor")
                {
                    behaviour.enabled = false;
                }
            }

            var capsule = root.GetComponent<CapsuleCollider>() ?? root.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);

            root.SetActive(true);
            return root;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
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

            var enterGo = new GameObject("EnterTrigger");
            enterGo.transform.SetParent(root.transform, false);
            enterGo.transform.localPosition = new Vector3(0f, 4f, 0f);
            var box = enterGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(58f, 8f, 8f);
            var trigger = enterGo.AddComponent<Trigger>();

            room = root.AddComponent<RoomComponent>();
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "enterTrigger", trigger);
            SetPrivate(room, "signalBus", bus);

            root.SetActive(true);
            InvokePrivate(room, "OnEnable");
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

            var throatGo = new GameObject("ThroatTrigger");
            throatGo.transform.SetParent(root.transform, false);
            throatGo.transform.localPosition = new Vector3(0f, 4f, 0f);
            var throatBox = throatGo.AddComponent<BoxCollider>();
            throatBox.isTrigger = true;
            throatBox.size = new Vector3(4f, 8f, 6f);
            var throatTrigger = throatGo.AddComponent<Trigger>();

            var westDoor = CreateDoor(root.transform, "DoorWest", new Vector3(-9f, 0f, 0f), bus);
            var eastDoor = CreateDoor(root.transform, "DoorEast", new Vector3(9f, 0f, 0f), bus);

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);
            SetPrivate(gate, "throatTrigger", throatTrigger);
            SetPrivate(gate, "westDoor", westDoor);
            SetPrivate(gate, "eastDoor", eastDoor);

            root.SetActive(true);
            InvokePrivate(gate, "OnEnable");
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
