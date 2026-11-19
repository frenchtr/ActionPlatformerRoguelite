using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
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
