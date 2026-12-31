using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public class ModuleStreamerTests
    {
        private readonly List<GameObject> spawned = new();

        [TearDown]
        public void TearDown()
        {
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
        public void RecenterHubToOrigin_ShiftsModulesAndPlayer_PreservesRelativeOffset()
        {
            var streamer = new ModuleStreamer();
            var hub = this.CreateModule("Hub", new Vector3(100f, 2f, 0f));
            var gate = this.CreateModule("Gate", new Vector3(120f, 2f, 0f));
            var player = new GameObject("Player");
            this.spawned.Add(player);
            player.transform.position = new Vector3(105f, 2f, 0f);

            var relative = player.transform.position - hub.transform.position;

            streamer.RegisterExisting(0, default, hub);
            // Simulate a second loaded module without a real scene handle — RegisterExisting only.
            // ApplyWorldDelta iterates loadedByIndex; register gate at index 1 via reflection-free path:
            // use a second RegisterExisting after swapping through public API only for index 0.
            // Instead drive ApplyWorldDelta via Recenter after manually placing both in the map
            // by registering hub, then using Link + a second register if possible.
            // ModuleStreamer only exposes RegisterExisting — register gate at 1.
            streamer.RegisterExisting(1, default, gate);

            LevelModule.LinkAdjacent(hub, gate);

            streamer.RecenterHubToOrigin(hub, player.transform);

            Assert.That(hub.transform.position.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(hub.transform.position.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(player.transform.position - hub.transform.position, Is.EqualTo(relative).Within(0.001f));
            Assert.That(gate.LinkedPrevious, Is.SameAs(hub));
            Assert.That(hub.LinkedNext, Is.SameAs(gate));
            Assert.That(
                Vector3.Distance(gate.transform.position, hub.transform.position),
                Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void RegisterExisting_TryGet_ReturnsModule()
        {
            var streamer = new ModuleStreamer();
            var hub = this.CreateModule("Hub", Vector3.zero);
            streamer.RegisterExisting(0, default(Scene), hub);

            Assert.That(streamer.TryGet(0, out var found), Is.True);
            Assert.That(found, Is.SameAs(hub));
            Assert.That(streamer.LoadedCount, Is.EqualTo(1));
        }

        [Test]
        public void RecenterHubToOrigin_ShiftsUnpackedCinemachineBrain_PreservesRelativeCameraOffset()
        {
            var brainType = FindType("Unity.Cinemachine.CinemachineBrain");
            Assume.That(brainType, Is.Not.Null, "Unity.Cinemachine.CinemachineBrain should be loaded.");

            var streamer = new ModuleStreamer();
            var hub = this.CreateModule("Hub", new Vector3(640f, 0f, 0f));
            var player = new GameObject("Player");
            this.spawned.Add(player);
            player.transform.position = new Vector3(611f, 0f, 0f);

            var cameraGo = new GameObject("Main Camera");
            this.spawned.Add(cameraGo);
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent(brainType);
            cameraGo.transform.position = new Vector3(611f, 4.4f, -13.9f);

            var expectedOffset = cameraGo.transform.position - player.transform.position;
            streamer.RegisterExisting(0, default, hub);

            streamer.RecenterHubToOrigin(hub, player.transform);

            Assert.That(cameraGo.transform.position.x, Is.EqualTo(-29f).Within(0.001f));
            Assert.That(
                cameraGo.transform.position - player.transform.position,
                Is.EqualTo(expectedOffset).Within(0.001f));
        }

        [Test]
        public void RecenterHubToOrigin_DoesNotDoubleShift_CinemachineBrainChildOfPlayer()
        {
            var brainType = FindType("Unity.Cinemachine.CinemachineBrain");
            Assume.That(brainType, Is.Not.Null, "Unity.Cinemachine.CinemachineBrain should be loaded.");

            var streamer = new ModuleStreamer();
            var hub = this.CreateModule("Hub", new Vector3(640f, 0f, 0f));
            var player = new GameObject("Player");
            this.spawned.Add(player);
            player.transform.position = new Vector3(611f, 0f, 0f);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.transform.SetParent(player.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 4.4f, -13.9f);
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent(brainType);

            var expectedOffset = cameraGo.transform.position - player.transform.position;
            streamer.RegisterExisting(0, default, hub);

            streamer.RecenterHubToOrigin(hub, player.transform);

            Assert.That(cameraGo.transform.position.x, Is.EqualTo(-29f).Within(0.001f));
            Assert.That(
                cameraGo.transform.position - player.transform.position,
                Is.EqualTo(expectedOffset).Within(0.001f));
        }

        [Test]
        public void RecenterHubToOrigin_ShiftsTrackedCinemachineCamera_PreservesRelativeOffset()
        {
            var vcamType = FindType("Unity.Cinemachine.CinemachineCamera");
            Assume.That(vcamType, Is.Not.Null, "Unity.Cinemachine.CinemachineCamera should be loaded.");

            var streamer = new ModuleStreamer();
            var hub = this.CreateModule("Hub", new Vector3(640f, 0f, 0f));
            var player = new GameObject("Player");
            this.spawned.Add(player);
            player.transform.position = new Vector3(611f, 0f, 0f);

            var vcamGo = new GameObject("DefaultVirtualCamera");
            this.spawned.Add(vcamGo);
            vcamGo.transform.position = new Vector3(611f, 4.4f, -13.9f);
            var vcam = vcamGo.AddComponent(vcamType);
            vcamType.GetProperty("Follow", BindingFlags.Instance | BindingFlags.Public)?.SetValue(vcam, player.transform);

            var expectedOffset = vcamGo.transform.position - player.transform.position;
            streamer.RegisterExisting(0, default, hub);

            streamer.RecenterHubToOrigin(hub, player.transform);

            Assert.That(vcamGo.transform.position.x, Is.EqualTo(-29f).Within(0.001f));
            Assert.That(
                vcamGo.transform.position - player.transform.position,
                Is.EqualTo(expectedOffset).Within(0.001f));
        }

        private static Type FindType(string fullName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (var i = 0; i < assemblies.Length; i++)
            {
                var type = assemblies[i].GetType(fullName);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private LevelModule CreateModule(string name, Vector3 position)
        {
            var root = new GameObject(name);
            this.spawned.Add(root);
            root.transform.position = position;
            var module = root.AddComponent<LevelModule>();

            var nextGo = new GameObject("Next");
            nextGo.transform.SetParent(root.transform, false);
            nextGo.transform.localPosition = Vector3.right;
            var next = nextGo.AddComponent<Coupler>();

            var prevGo = new GameObject("Previous");
            prevGo.transform.SetParent(root.transform, false);
            prevGo.transform.localPosition = Vector3.left;
            var prev = prevGo.AddComponent<Coupler>();

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(LevelModule).GetField("next", flags)?.SetValue(module, next);
            typeof(LevelModule).GetField("previous", flags)?.SetValue(module, prev);
            next.SetModule(module);
            prev.SetModule(module);
            return module;
        }
    }
}
