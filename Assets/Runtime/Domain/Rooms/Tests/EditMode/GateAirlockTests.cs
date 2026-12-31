using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Core;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class GateAirlockTests
    {
        private ScriptableSignalBus bus;
        private GameObject playerGo;

        [SetUp]
        public void SetUp()
        {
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
        public void PrepareAirlock_SealsEastDoor_AndLeavesWestDoorUnlocked()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out _);

            try
            {
                gate.PrepareAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
                Assert.That(gate.AirlockEngaged, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void MarkAsCap_PreventsPrepareAndEngageAirlock()
        {
            var gateGo = CreateGate("WestCap", new Vector3(-20f, 0f, 0f), this.bus, out var gate, out _);

            try
            {
                gate.MarkAsCap();
                gate.PrepareAirlock();
                gate.EngageAirlock();

                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.False);
                Assert.That(gate.AirlockEngaged, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EngageAirlock_SealsWestDoor_UnsealsEastDoor_AndPublishesSignals()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out _);
            var lockedTargets = new List<ILockable>();
            var unlockedTargets = new List<ILockable>();
            ((ISignalBus)this.bus).Subscribe<DoorLockedSignal>(s => lockedTargets.Add(s.Target));
            ((ISignalBus)this.bus).Subscribe<DoorUnlockedSignal>(s => unlockedTargets.Add(s.Target));

            try
            {
                gate.PrepareAirlock();
                lockedTargets.Clear();
                unlockedTargets.Clear();

                gate.EngageAirlock();
                // Repeated calls must be no-ops (e.g. RoomEntranceSeal later locks EastDoor again).
                gate.EastLockable.Lock(animate: false);
                gate.EngageAirlock();

                Assert.That(gate.AirlockEngaged, Is.True);
                Assert.That(gate.WestLockable.IsLocked, Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
                Assert.That(lockedTargets, Contains.Item(gate.WestLockable));
                Assert.That(unlockedTargets, Has.Count.EqualTo(1));
                Assert.That(unlockedTargets[0], Is.SameAs(gate.EastLockable));
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void RearmAirlock_OpensWestDoor_AfterTheRoomSealedTheExit()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out _);

            try
            {
                gate.PrepareAirlock();
                gate.EngageAirlock();
                gate.EastLockable.Lock(animate: false);

                Assert.That(gate.AirlockEngaged, Is.True);
                Assert.That(gate.WestLockable.IsLocked, Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.True);

                gate.RearmAirlock();

                Assert.That(gate.AirlockEngaged, Is.False);
                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public async Task WireAdvanceListener_RearmsAGateAlreadyPassedThisRun()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out _);
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();

            try
            {
                gate.PrepareAirlock();
                gate.EngageAirlock();
                gate.EastLockable.Lock(animate: false);

                definition.SetEntries(new[]
                {
                    new EncounterChainEntry("Hub", RoomType.Home),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("TeachingHorde", RoomType.Horde),
                });

                var streamer = new ModuleStreamer();
                streamer.RegisterExisting(1, gateGo.scene, gate.LevelModule);

                var navigator = new EncounterChainNavigator();
                navigator.Bind(new RunSequence(definition));
                var seam = new ChainSeamCoordinator(
                    navigator,
                    () => streamer,
                    () => false,
                    () => false,
                    () => 0);

                await seam.WireAdvanceListenerAsync(0);

                Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(1));
                Assert.That(gate.AirlockEngaged, Is.False);
                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void OnThroatEntered_WhenArmed_FiresPlayerPassedThroat_AndEngagesAirlock()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out var throatTrigger);
            var passedGates = new List<Gate>();
            gate.PlayerPassedThroat += g => passedGates.Add(g);

            try
            {
                gate.PrepareAirlock();
                gate.SetThroatArmed(true);

                this.playerGo.transform.position = new Vector3(40f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(throatTrigger, "FixedUpdate");

                Assert.That(passedGates, Has.Count.EqualTo(1));
                Assert.That(passedGates[0], Is.SameAs(gate));
                Assert.That(gate.AirlockEngaged, Is.True);
                Assert.That(gate.WestLockable.IsLocked, Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void OnThroatEntered_WhenUnarmedWithoutRunController_StillEngagesAirlock()
        {
            var gateGo = CreateGate("StandaloneGate", new Vector3(40f, 0f, 0f), this.bus, out var gate, out var throatTrigger);
            var passedCount = 0;
            gate.PlayerPassedThroat += _ => passedCount++;

            try
            {
                gate.PrepareAirlock();
                gate.SetThroatArmed(false);

                this.playerGo.transform.position = new Vector3(40f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(throatTrigger, "FixedUpdate");

                Assert.That(passedCount, Is.EqualTo(1));
                Assert.That(gate.AirlockEngaged, Is.True);
                Assert.That(gate.WestLockable.IsLocked, Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void OnThroatEntered_WhenWestDoorLocked_DoesNotFireOrUnsealEastDoor()
        {
            var gateGo = CreateGate("Gate (2)", new Vector3(120f, 0f, 0f), this.bus, out var gate, out var throatTrigger);
            var passedCount = 0;
            gate.PlayerPassedThroat += _ => passedCount++;

            try
            {
                gate.PrepareAirlock();
                gate.WestLockable.Lock(animate: false);
                gate.SetThroatArmed(true);

                this.playerGo.transform.position = new Vector3(120f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(throatTrigger, "FixedUpdate");

                Assert.That(passedCount, Is.EqualTo(0));
                Assert.That(gate.AirlockEngaged, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void SetThroatArmed_Engages_WhenPlayerCrossedThroatWhileDisarmed()
        {
            var gateGo = CreateGate("GateLateArm", new Vector3(200f, 0f, 0f), this.bus, out var gate, out var throatTrigger);
            var passedCount = 0;
            gate.PlayerPassedThroat += _ => passedCount++;

            RunPresence.Register();
            try
            {
                gate.PrepareAirlock();

                // Player crosses throat before the seam arms it (Crossroads → Shop race).
                this.playerGo.transform.position = new Vector3(200f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(throatTrigger, "FixedUpdate");

                Assert.That(gate.AirlockEngaged, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);

                // Walk to the locked east door, then late-arm the throat.
                this.playerGo.transform.position = new Vector3(208f, 0f, 0f);
                Physics.SyncTransforms();
                gate.SetThroatArmed(true);

                Assert.That(passedCount, Is.EqualTo(1));
                Assert.That(gate.AirlockEngaged, Is.True);
                Assert.That(gate.EastLockable.IsLocked, Is.False);
            }
            finally
            {
                RunPresence.Unregister();
                Object.DestroyImmediate(gateGo);
            }
        }

        [Test]
        public void EnemyWithCharacterMovementController_DoesNotTriggerGateThroatOrDoorProximity()
        {
            var gateGo = CreateGate("Gate (1)", new Vector3(40f, 0f, 0f), this.bus, out var gate, out var throatTrigger);
            var enemyGo = CreateEnemyWithMovementController("PatrolSlashEnemy", new Vector3(31f, 0f, 0f));
            var passedCount = 0;
            gate.PlayerPassedThroat += _ => passedCount++;

            var proximityTriggerGo = new GameObject("ProximityTrigger");
            proximityTriggerGo.SetActive(false);
            proximityTriggerGo.transform.SetParent(gate.WestDoor.transform, false);
            var proximityBox = proximityTriggerGo.AddComponent<BoxCollider>();
            proximityBox.isTrigger = true;
            proximityBox.center = new Vector3(0f, 4f, 0f);
            proximityBox.size = new Vector3(10f, 8f, 8f);
            var proximityTrigger = proximityTriggerGo.AddComponent<Trigger>();
            var proximityController = proximityTriggerGo.AddComponent<DoorProximityController>();
            SetPrivate(proximityController, "door", gate.WestDoor);
            SetPrivate(proximityController, "trigger", proximityTrigger);
            SetPrivate(proximityController, "signalBus", this.bus);
            proximityTriggerGo.SetActive(true);

            try
            {
                gate.PrepareAirlock();
                gate.SetThroatArmed(true);

                // Enemy overlapping DoorWest proximity trigger must not register as an occupant or open the door.
                Physics.SyncTransforms();
                InvokePrivate(proximityTrigger, "FixedUpdate");

                Assert.That(proximityController.HasOccupants, Is.False);
                Assert.That(gate.WestDoor.CurrentState, Is.EqualTo(DoorState.Closed));

                // Enemy overlapping ThroatTrigger must not pass the throat or engage the airlock.
                enemyGo.transform.position = new Vector3(40f, 0f, 0f);
                Physics.SyncTransforms();
                InvokePrivate(throatTrigger, "FixedUpdate");

                Assert.That(gate.IsPlayerInThroat(), Is.False);
                Assert.That(passedCount, Is.EqualTo(0));
                Assert.That(gate.AirlockEngaged, Is.False);
                Assert.That(gate.WestLockable.IsLocked, Is.False);
                Assert.That(gate.EastLockable.IsLocked, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(gateGo);
            }
        }

        private static GameObject CreateEnemyWithMovementController(string name, Vector3 position)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.position = position;

            var movementType = typeof(Gate).Assembly.GetType(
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

        private static GameObject CreateGate(
            string name,
            Vector3 position,
            ScriptableSignalBus bus,
            out Gate gate,
            out Trigger throatTrigger)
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
            throatTrigger = throatGo.AddComponent<Trigger>();

            var westDoor = CreateDoor(root.transform, "DoorWest", new Vector3(-9f, 0f, 0f), bus);
            var eastDoor = CreateDoor(root.transform, "DoorEast", new Vector3(9f, 0f, 0f), bus);

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);
            SetPrivate(gate, "throatTrigger", throatTrigger);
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
