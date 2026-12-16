using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class FlankStrikeTimelineTests
    {
        [Test]
        public void Begin_TelegraphsBeforeTheHitAndLocksTracking()
        {
            var enemy = CreateFlank(out var flank, out var sensor, out _);
            var player = new GameObject("Player");
            try
            {
                SetPrivate(flank, "telegraphDuration", 0.6f);
                SetPrivate(flank, "trackingLockWindow", 0.25f);
                SetPrivate(flank, "activeDuration", 0.05f);
                SetPrivate(flank, "recoveryDuration", 0.05f);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);

                Assert.That(flank.Begin(), Is.True);
                Assert.That(flank.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(flank.ScheduledTelegraphDuration, Is.EqualTo(0.6f).Within(0.0001f));

                flank.Tick(0.3f);
                Assert.That(flank.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));

                flank.Tick(0.3f);
                Assert.That(flank.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Commit_OpenArena_UsesABehindX()
        {
            var enemy = CreateFlank(out var flank, out var sensor, out var arena);
            var player = CreateFacedPlayer(0f, facingSign: 1);
            try
            {
                SetPrivate(flank, "strikeDepth", 1.2f);
                SetPrivate(arena, "arenaFallbackHalfWidth", 10f);
                SetPrivate(arena, "arenaEdgeMargin", 0f);
                enemy.transform.position = Vector3.zero;
                arena.RefreshArena();
                sensor.SetPlayerTarget(player.transform);

                flank.CommitPlacement();

                Assert.That(flank.CommittedBehind, Is.True);
                Assert.That(flank.CommittedX, Is.EqualTo(-1.2f).Within(0.0001f));
                Assert.That(
                    FlankStrikeBehaviour.ExpectedBackstabAmount(12f, flank.CommittedX, 0f, 1),
                    Is.EqualTo(18f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Commit_AgainstTheFacingWall_UsesAFrontX()
        {
            var enemy = CreateFlank(out var flank, out var sensor, out var arena);
            // Sit just inside the left bound so a behind commit clamps onto the player.
            var player = CreateFacedPlayer(-9.98f, facingSign: 1);
            try
            {
                SetPrivate(flank, "strikeDepth", 1.2f);
                // ArenaBoundsSensor already bakes margin into ArenaMinX/MaxX.
                SetPrivate(arena, "arenaFallbackHalfWidth", 10f);
                SetPrivate(arena, "arenaEdgeMargin", 0f);
                enemy.transform.position = Vector3.zero;
                arena.RefreshArena();
                sensor.SetPlayerTarget(player.transform);

                flank.CommitPlacement();

                Assert.That(flank.CommittedBehind, Is.False);
                Assert.That(
                    FlankStrikeBehaviour.ExpectedBackstabAmount(12f, flank.CommittedX, -9.98f, 1),
                    Is.EqualTo(12f).Within(0.0001f));
                Assert.That(BackstabDamage.IsBehind(flank.CommittedX, -9.98f, 1), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        private static GameObject CreateFacedPlayer(float x, int facingSign)
        {
            var player = new GameObject("Player");
            player.SetActive(false);
            var movement = player.AddComponent<CharacterMovementController>();
            movement.SetFacingSign(facingSign);
            player.SetActive(true);
            player.transform.position = new Vector3(x, 0f, 0f);
            return player;
        }

        private static GameObject CreateFlank(
            out FlankStrikeBehaviour flank,
            out PlayerTargetSensor sensor,
            out ArenaBoundsSensor arena)
        {
            var enemy = new GameObject("Flank");
            enemy.SetActive(false);
            sensor = enemy.AddComponent<PlayerTargetSensor>();
            arena = enemy.AddComponent<ArenaBoundsSensor>();
            enemy.AddComponent<AICommandBridge>();
            flank = enemy.AddComponent<FlankStrikeBehaviour>();
            SetPrivate(flank, "targetSensor", sensor);
            SetPrivate(flank, "arenaBoundsSensor", arena);
            SetPrivate(flank, "commandBridge", enemy.GetComponent<AICommandBridge>());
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
