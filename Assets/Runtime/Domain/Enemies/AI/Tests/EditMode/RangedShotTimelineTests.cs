using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class RangedShotTimelineTests
    {
        [TearDown]
        public void DestroyLeftoverArrows()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null)
                {
                    Object.DestroyImmediate(arrows[i].gameObject);
                }
            }
        }

        [Test]
        public void Telegraph_ShowsBeforeTheArrow_AndActiveFiresOnce()
        {
            var enemy = CreateShot(out var shot, out var sensor);
            var player = new GameObject("Player");
            try
            {
                player.transform.position = new Vector3(6f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(shot.Begin(), Is.True);
                Assert.That(shot.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(shot.ShotsFired, Is.EqualTo(0));
                Assert.That(CountArrows(), Is.EqualTo(0));

                shot.Tick(0.4f);
                Assert.That(shot.Phase, Is.EqualTo(AttackExecutionPhase.Active));
                Assert.That(shot.ShotsFired, Is.EqualTo(1));
                Assert.That(CountArrows(), Is.EqualTo(1));

                var arrow = FindArrow();
                Assert.That(arrow.Damage, Is.EqualTo(30f));
                var start = arrow.transform.position;
                arrow.Tick(0.05f);
                Assert.That(arrow.transform.position.x, Is.GreaterThan(start.x));

                shot.Tick(0.1f);
                Assert.That(shot.ShotsFired, Is.EqualTo(1));
                Assert.That(CountArrows(), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ParryInTheWindow_CancelsBeforeTheArrowSpawns()
        {
            var enemy = CreateShot(out var shot, out var sensor);
            var player = new GameObject("Player");
            try
            {
                player.transform.position = new Vector3(6f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(shot.Begin(), Is.True);
                shot.Tick(0.1f);
                Assert.That(shot.IsParryWindowOpen, Is.True);
                Assert.That(shot.TryDeflect(shot), Is.True);
                Assert.That(shot.IsRunning, Is.False);
                Assert.That(shot.Phase, Is.EqualTo(AttackExecutionPhase.Idle));

                shot.Tick(1f);
                Assert.That(shot.ShotsFired, Is.EqualTo(0));
                Assert.That(CountArrows(), Is.EqualTo(0));
                Assert.That(shot.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Arrow_DamagesAnotherHealthTarget_AndIgnoresTheOwner()
        {
            var owner = CreateBody("Owner", new Vector3(0f, 0f, 0f), out var ownerHealth);
            var target = CreateBody("Target", new Vector3(3f, 0f, 0f), out var targetHealth);
            var arrow = ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                Speed = 20f,
                Lifetime = 2f,
                Damage = 12f,
                HitboxSize = new Vector3(0.4f, 0.4f, 0.6f),
                HitMask = ~0,
                Owner = owner.transform,
                Source = null,
            });
            try
            {
                Physics.SyncTransforms();
                for (var i = 0; i < 8 && arrow != null; i++)
                {
                    arrow.Tick(0.05f);
                }

                Assert.That(ownerHealth.Health.Current.Value, Is.EqualTo(100f));
                Assert.That(targetHealth.Health.Current.Value, Is.EqualTo(88f));
                Assert.That(arrow == null, Is.True);
            }
            finally
            {
                if (arrow != null)
                {
                    Object.DestroyImmediate(arrow.gameObject);
                }

                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void Arrow_StopsOnAWallWithoutAHealthTarget()
        {
            var wall = new GameObject("Wall");
            wall.SetActive(false);
            var box = wall.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            wall.transform.position = new Vector3(1f, 0f, 0f);
            wall.SetActive(true);

            var arrow = ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                Speed = 12f,
                Lifetime = 3f,
                Damage = 12f,
                HitboxSize = new Vector3(0.4f, 0.4f, 0.6f),
                HitMask = ~0,
            });
            try
            {
                Physics.SyncTransforms();
                for (var i = 0; i < 10 && arrow != null; i++)
                {
                    arrow.Tick(0.1f);
                }

                Assert.That(arrow == null, Is.True);
                Assert.That(CountArrows(), Is.EqualTo(0));
            }
            finally
            {
                if (arrow != null)
                {
                    Object.DestroyImmediate(arrow.gameObject);
                }

                Object.DestroyImmediate(wall);
            }
        }

        private static GameObject CreateShot(out RangedShotBehaviour shot, out PlayerTargetSensor sensor)
        {
            var enemy = new GameObject("Ranged");
            enemy.SetActive(false);
            sensor = enemy.AddComponent<PlayerTargetSensor>();
            shot = enemy.AddComponent<RangedShotBehaviour>();
            var bow = new GameObject("Bow");
            bow.transform.SetParent(enemy.transform, false);
            WeaponCast.ApplyBow(bow);
            enemy.SetActive(true);
            InvokeMessage(shot, "Awake");
            return enemy;
        }

        private static GameObject CreateBody(string name, Vector3 position, out HealthBehaviour health)
        {
            var body = new GameObject(name);
            body.SetActive(false);
            var box = body.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            health = body.AddComponent<HealthBehaviour>();
            body.transform.position = position;
            body.SetActive(true);
            InvokeMessage(health, "Awake");
            return body;
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private static int CountArrows()
        {
            return Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        private static ArrowProjectile FindArrow()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(arrows, Has.Length.EqualTo(1));
            return arrows[0];
        }
    }
}
