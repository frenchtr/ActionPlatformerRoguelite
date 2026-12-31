using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Tests.EditMode
{
    public class TriggerOverlapTests
    {
        private readonly List<Object> owned = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = this.owned.Count - 1; i >= 0; i--)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
        }

        [Test]
        public void DenseVolume_StillFiresEnteredForPlayer()
        {
            var triggerGo = new GameObject("DenseEnter");
            this.owned.Add(triggerGo);
            var box = triggerGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(40f, 10f, 24f);
            box.center = new Vector3(0f, 5f, 0f);
            var trigger = triggerGo.AddComponent<Trigger>();
            Invoke(trigger, "Awake");

            // Pack more solid colliders than the old fixed NonAlloc buffer (32).
            for (var i = 0; i < 48; i++)
            {
                var clutter = new GameObject("Clutter_" + i);
                this.owned.Add(clutter);
                clutter.transform.position = new Vector3((i % 8) - 3.5f, 0.5f, (i / 8) - 2.5f);
                var clutterBox = clutter.AddComponent<BoxCollider>();
                clutterBox.size = Vector3.one;
            }

            var player = new GameObject("DensePlayer");
            this.owned.Add(player);
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);
            var capsule = player.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);

            Physics.SyncTransforms();

            var entered = 0;
            trigger.Entered += _ => entered++;

            Invoke(trigger, "FixedUpdate");

            Assert.That(
                entered,
                Is.GreaterThan(0),
                "Player must still raise Entered when the volume is packed with prop colliders.");
            Assert.That(trigger.IsOverlapping(capsule), Is.True);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
