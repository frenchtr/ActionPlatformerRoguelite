using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run.Tests.EditMode
{
    public class ChainSeamUnlockTests
    {
        [Test]
        public async Task RoomEnterOnGateWithoutThroat_UnlocksNextModuleInhabitants()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            GameObject gateGo = null;
            GameObject roomGo = null;

            try
            {
                definition.SetEntries(new[]
                {
                    new EncounterChainEntry("Hub", RoomType.Home),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Combat_01", RoomType.Horde),
                });

                gateGo = CreateGateRoomShell("Gate", out var gateRoom, out var gateModule);
                roomGo = CreateHordeShell("Combat_01", out var hordeRoom, out var hordeModule);
                LevelModule.LinkAdjacent(gateModule, hordeModule);

                var streamer = new ModuleStreamer();
                streamer.RegisterExisting(1, gateGo.scene, gateModule);
                streamer.RegisterExisting(2, roomGo.scene, hordeModule);

                var navigator = new EncounterChainNavigator();
                navigator.Bind(new EncounterChain(definition));
                navigator.CommitAdvance(0);

                var seam = new ChainSeamCoordinator(
                    navigator,
                    () => streamer,
                    () => false,
                    () => false,
                    () => 0);

                await seam.WireAdvanceListenerAsync(0);
                Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(1));
                Assert.That(hordeRoom.InhabitantsUnlocked, Is.False);

                // Gate scenes without a Gate throat fall back to Room.PlayerEntered.
                InvokePrivate(seam, "OnRoomPlayerEntered", gateRoom);

                Assert.That(hordeRoom.InhabitantsUnlocked, Is.True);
            }
            finally
            {
                if (gateGo != null)
                {
                    Object.DestroyImmediate(gateGo);
                }

                if (roomGo != null)
                {
                    Object.DestroyImmediate(roomGo);
                }

                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public async Task GateThroatPass_UnlocksNextModuleInhabitants()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            GameObject gateGo = null;
            GameObject roomGo = null;

            try
            {
                definition.SetEntries(new[]
                {
                    new EncounterChainEntry("Hub", RoomType.Home),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Combat_01", RoomType.Horde),
                });

                gateGo = CreateGateWithThroat("Gate", out var gate);
                roomGo = CreateHordeShell("Combat_01", out var hordeRoom, out var hordeModule);
                LevelModule.LinkAdjacent(gate.LevelModule, hordeModule);

                var streamer = new ModuleStreamer();
                streamer.RegisterExisting(1, gateGo.scene, gate.LevelModule);
                streamer.RegisterExisting(2, roomGo.scene, hordeModule);

                var navigator = new EncounterChainNavigator();
                navigator.Bind(new EncounterChain(definition));
                navigator.CommitAdvance(0);

                var seam = new ChainSeamCoordinator(
                    navigator,
                    () => streamer,
                    () => false,
                    () => false,
                    () => 0);

                await seam.WireAdvanceListenerAsync(0);
                Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(1));
                Assert.That(hordeRoom.InhabitantsUnlocked, Is.False);

                gate.SetThroatArmed(true);
                InvokePrivate(seam, "OnGatePlayerPassedThroat", gate);

                Assert.That(hordeRoom.InhabitantsUnlocked, Is.True);
            }
            finally
            {
                if (gateGo != null)
                {
                    Object.DestroyImmediate(gateGo);
                }

                if (roomGo != null)
                {
                    Object.DestroyImmediate(roomGo);
                }

                Object.DestroyImmediate(definition);
            }
        }

        private static GameObject CreateGateRoomShell(
            string name,
            out RoomModule room,
            out LevelModule module)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "West", new Vector3(-14f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "East", new Vector3(14f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var enterGo = new GameObject("Enter");
            enterGo.transform.SetParent(root.transform, false);
            var box = enterGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(28f, 10f, 10f);
            box.center = new Vector3(0f, 5f, 0f);
            var enterTrigger = enterGo.AddComponent<Trigger>();

            room = root.AddComponent<RoomModule>();
            room.Configure(RoomType.Gate, name);
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "enterTrigger", enterTrigger);

            root.SetActive(true);
            return root;
        }

        private static GameObject CreateGateWithThroat(string name, out Gate gate)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            var module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "West", new Vector3(-14f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "East", new Vector3(14f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var throatGo = new GameObject("ThroatTrigger");
            throatGo.transform.SetParent(root.transform, false);
            var box = throatGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(8f, 8f, 6f);
            box.center = new Vector3(0f, 4f, 0f);
            var throatTrigger = throatGo.AddComponent<Trigger>();

            gate = root.AddComponent<Gate>();
            SetPrivate(gate, "levelModule", module);
            SetPrivate(gate, "throatTrigger", throatTrigger);
            root.SetActive(true);
            return root;
        }

        private static GameObject CreateHordeShell(
            string name,
            out RoomModule room,
            out LevelModule module)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            module = root.AddComponent<LevelModule>();
            var prev = CreateCoupler(root.transform, "West", new Vector3(-72f, 0f, 0f), module);
            var next = CreateCoupler(root.transform, "East", new Vector3(72f, 0f, 0f), module);
            SetPrivate(module, "previous", prev);
            SetPrivate(module, "next", next);

            var enterGo = new GameObject("Enter");
            enterGo.transform.SetParent(root.transform, false);
            var box = enterGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(144f, 10f, 10f);
            var enterTrigger = enterGo.AddComponent<Trigger>();

            room = root.AddComponent<RoomModule>();
            room.Configure(RoomType.Horde, name);
            SetPrivate(room, "levelModule", module);
            SetPrivate(room, "enterTrigger", enterTrigger);

            root.SetActive(true);
            return root;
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
            method.Invoke(target, args);
        }
    }
}
