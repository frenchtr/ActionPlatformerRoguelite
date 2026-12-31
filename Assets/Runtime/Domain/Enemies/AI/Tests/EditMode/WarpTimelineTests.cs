using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class WarpTimelineTests
    {
        [Test]
        public void ActiveEnter_TeleportsBehindThePlayer()
        {
            var enemy = CreateWarp(out var warp, out var sensor, false, out _);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(warp, "telegraphDuration", 0.6f);
                SetPrivate(warp, "warpBehindOffset", 2.2f);
                player.transform.position = new Vector3(4f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(warp.Begin(), Is.True);
                Assert.That(warp.DestinationX, Is.EqualTo(6.2f).Within(0.0001f));
                warp.Tick(0.6f);
                Assert.That(warp.BodyPosition.x, Is.EqualTo(6.2f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Destination_ClampsToTheArena()
        {
            var enemy = CreateWarp(out var warp, out var sensor, true, out var arena);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(arena, "arenaMinX", -20f);
                SetPrivate(arena, "arenaMaxX", 5f);
                SetPrivate(arena, "arenaProbed", true);
                SetPrivate(warp, "warpBehindOffset", 2.2f);
                player.transform.position = new Vector3(4f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(warp.Begin(), Is.True);
                Assert.That(warp.DestinationX, Is.EqualTo(5f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        private static GameObject CreateWarp(
            out WarpBehaviour warp,
            out PlayerTargetSensor sensor,
            bool withArena,
            out ArenaBoundsSensor arena)
        {
            var enemy = new GameObject("Warp");
            enemy.SetActive(false);
            sensor = enemy.AddComponent<PlayerTargetSensor>();
            arena = withArena ? enemy.AddComponent<ArenaBoundsSensor>() : null;
            warp = enemy.AddComponent<WarpBehaviour>();
            enemy.SetActive(true);
            return enemy;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
