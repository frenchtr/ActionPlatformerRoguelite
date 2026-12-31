using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class GroundSlamTimelineTests
    {
        [Test]
        public void Telegraph_LocksXInsideTheWindow_ClampsToArena_AndDoesNotMoveTheBody()
        {
            var enemy = CreateEnemy(out var slam, out var sensor, out var arena);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(arena, "arenaMinX", -20f);
                SetPrivate(arena, "arenaMaxX", 5f);
                SetPrivate(arena, "arenaProbed", true);
                SetPrivate(slam, "telegraphDuration", 1f);
                SetPrivate(slam, "trackingLockWindow", 0.25f);

                player.transform.position = new Vector3(3f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);
                var body = enemy.transform.position;

                Assert.That(slam.Begin(), Is.True);
                Assert.That(slam.LockedCenter.x, Is.EqualTo(3f).Within(0.0001f));

                player.transform.position = new Vector3(4f, 0f, 0f);
                slam.Tick(0.4f);
                Assert.That(slam.LockedCenter.x, Is.EqualTo(4f).Within(0.0001f));

                player.transform.position = new Vector3(9f, 1f, 0f);
                slam.Tick(0.3f);
                Assert.That(slam.LockedCenter.x, Is.EqualTo(5f).Within(0.0001f));

                player.transform.position = new Vector3(12f, 0f, 0f);
                slam.Tick(0.1f);
                Assert.That(slam.LockedCenter.x, Is.EqualTo(5f).Within(0.0001f));
                Assert.That(enemy.transform.position, Is.EqualTo(body));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Active_OverlapsEachTargetOnce()
        {
            var enemy = CreateEnemy(out var slam, out var sensor, out _);
            var player = new GameObject("Player");
            var targetGo = new GameObject("Target");
            try
            {
                SetPrivate(slam, "telegraphDuration", 0.25f);
                SetPrivate(slam, "activeDuration", 0.3f);
                SetPrivate(slam, "damage", 20f);
                SetPrivate(slam, "hitMask", (LayerMask)~0);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                targetGo.transform.position = new Vector3(2f, 0.6f, 0f);
                var collider = targetGo.AddComponent<BoxCollider>();
                collider.size = Vector3.one * 0.4f;
                var health = targetGo.AddComponent<HealthBehaviour>();
                SetPrivate(health, "baseMaximum", 100f);
                Invoke(health, "Awake");
                Physics.SyncTransforms();

                Assert.That(slam.Begin(), Is.True);
                slam.Tick(0.25f);
                slam.Tick(0.1f);

                Assert.That(health.Health.Current.Value, Is.EqualTo(80f).Within(0.0001f));
                Assert.That(enemy.transform.position, Is.EqualTo(Vector3.zero));
            }
            finally
            {
                Object.DestroyImmediate(targetGo);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        private static GameObject CreateEnemy(
            out GroundSlamBehaviour slam,
            out PlayerTargetSensor sensor,
            out ArenaBoundsSensor arena)
        {
            var enemy = new GameObject("GroundSlam");
            enemy.SetActive(false);
            sensor = enemy.AddComponent<PlayerTargetSensor>();
            arena = enemy.AddComponent<ArenaBoundsSensor>();
            slam = enemy.AddComponent<GroundSlamBehaviour>();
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

            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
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
