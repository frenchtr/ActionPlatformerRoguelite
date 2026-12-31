using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class MeleeSlashTimelineTests
    {
        [Test]
        public void TwoSwipes_StayRunningAcrossTheCompletionBoundary()
        {
            var enemy = CreateSlash(out var slash, out var sensor);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(slash, "telegraphDuration", 0.25f);
                SetPrivate(slash, "activeDuration", 0.05f);
                SetPrivate(slash, "recoveryDuration", 0.05f);
                SetPrivate(slash, "comboTelegraphScale", 1f);
                SetPrivate(slash, "comboRecoveryScale", 0.4f);
                SetPrivate(slash, "baseSwipeCount", 2);
                SetPrivate(slash, "usePhaseSwipeCount", false);
                SetPrivate(slash, "lungeDistance", 0f);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(slash.Begin(), Is.True);
                slash.Tick(0.25f);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Active));
                Assert.That(slash.SwipeIndex, Is.EqualTo(0));

                slash.Tick(0.05f);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Recovery));

                slash.Tick(0.02f);
                Assert.That(slash.IsRunning, Is.True);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(slash.SwipeIndex, Is.EqualTo(1));
                Assert.That(slash.ScheduledTelegraphDuration, Is.EqualTo(0.25f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void DeflectOnTheFirstSwipe_DoesNotStartTheSecond()
        {
            var enemy = CreateSlash(out var slash, out var sensor);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(slash, "telegraphDuration", 0.5f);
                SetPrivate(slash, "preImpactDefenseWindow", 0.35f);
                SetPrivate(slash, "baseSwipeCount", 2);
                SetPrivate(slash, "usePhaseSwipeCount", false);
                SetPrivate(slash, "isParryable", true);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(slash.Begin(), Is.True);
                slash.Tick(0.2f);
                Assert.That(slash.TryDeflect(null), Is.True);
                Assert.That(slash.IsRunning, Is.False);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
                Assert.That(slash.SwipeIndex, Is.EqualTo(0));

                slash.Tick(1f);
                Assert.That(slash.IsRunning, Is.False);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
                Assert.That(slash.SwipeIndex, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ResolveDistance_ClampsToTheGapAndToLungeDistance()
        {
            Assert.That(LungeMotion.ResolveDistance(0f, true, 10f, 3f), Is.EqualTo(3f).Within(0.0001f));
            Assert.That(LungeMotion.ResolveDistance(0f, true, 2.2f, 4f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(LungeMotion.ResolveDistance(0f, true, 0.5f, 4f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(LungeMotion.ResolveDistance(0f, false, 10f, 4f), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void FollowUpLunge_UsesTheClampedDistance()
        {
            var enemy = new GameObject("Slash");
            var player = new GameObject("Player");
            try
            {
                enemy.SetActive(false);
                var sensor = enemy.AddComponent<PlayerTargetSensor>();
                var motion = enemy.AddComponent<AIMotionModule>();
                var slash = enemy.AddComponent<MeleeSlashBehaviour>();
                enemy.SetActive(true);

                SetPrivate(slash, "telegraphDuration", 0.25f);
                SetPrivate(slash, "activeDuration", 0.2f);
                SetPrivate(slash, "recoveryDuration", 0.05f);
                SetPrivate(slash, "comboTelegraphScale", 1f);
                SetPrivate(slash, "comboRecoveryScale", 1f);
                SetPrivate(slash, "baseSwipeCount", 2);
                SetPrivate(slash, "usePhaseSwipeCount", false);
                SetPrivate(slash, "lungeDistance", 3f);
                SetPrivate(slash, "lungeOnFirstSwipe", false);

                player.transform.position = new Vector3(10f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(slash.Begin(), Is.True);
                slash.Tick(0.25f);
                Assert.That(GetPrivate<float>(motion, "burstSpeed"), Is.EqualTo(0f).Within(0.0001f));

                slash.Tick(0.05f);
                slash.Tick(0.05f);
                Assert.That(slash.SwipeIndex, Is.EqualTo(1));
                slash.Tick(0.25f);
                Assert.That(slash.Phase, Is.EqualTo(AttackExecutionPhase.Active));
                Assert.That(GetPrivate<float>(motion, "burstSpeed"), Is.EqualTo(15f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void FollowUpLunge_ClampsToTheRemainingGap()
        {
            var enemy = new GameObject("Slash");
            var player = new GameObject("Player");
            try
            {
                enemy.SetActive(false);
                var sensor = enemy.AddComponent<PlayerTargetSensor>();
                var motion = enemy.AddComponent<AIMotionModule>();
                var slash = enemy.AddComponent<MeleeSlashBehaviour>();
                enemy.SetActive(true);

                SetPrivate(slash, "telegraphDuration", 0.25f);
                SetPrivate(slash, "activeDuration", 0.2f);
                SetPrivate(slash, "recoveryDuration", 0.05f);
                SetPrivate(slash, "comboTelegraphScale", 1f);
                SetPrivate(slash, "comboRecoveryScale", 1f);
                SetPrivate(slash, "baseSwipeCount", 2);
                SetPrivate(slash, "usePhaseSwipeCount", false);
                SetPrivate(slash, "lungeDistance", 3f);
                SetPrivate(slash, "lungeOnFirstSwipe", false);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(slash.Begin(), Is.True);
                slash.Tick(0.25f);
                slash.Tick(0.05f);
                slash.Tick(0.05f);
                slash.Tick(0.25f);
                Assert.That(GetPrivate<float>(motion, "burstSpeed"), Is.EqualTo(4f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        private static GameObject CreateSlash(out MeleeSlashBehaviour slash, out PlayerTargetSensor sensor)
        {
            var enemy = new GameObject("Slash");
            enemy.SetActive(false);
            sensor = enemy.AddComponent<PlayerTargetSensor>();
            slash = enemy.AddComponent<MeleeSlashBehaviour>();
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

        private static T GetPrivate<T>(object target, string fieldName)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(target);
        }
    }
}
