using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class BeamAttackTimelineTests
    {
        [Test]
        public void BeamLength_UsesTheFacingArenaWall()
        {
            var enemy = new GameObject("Beam");
            try
            {
                enemy.SetActive(false);
                var arena = enemy.AddComponent<ArenaBoundsSensor>();
                var beam = enemy.AddComponent<BeamAttackBehaviour>();
                enemy.SetActive(true);
                SetPrivate(arena, "arenaMinX", -10f);
                SetPrivate(arena, "arenaMaxX", 10f);
                SetPrivate(arena, "arenaProbed", true);
                SetPrivate(beam, "usePhaseSweepCount", false);

                Assert.That(beam.Begin(), Is.True);
                Assert.That(beam.BeamSize.x, Is.EqualTo(11.5f).Within(0.0001f));
                Assert.That(beam.BeamSize.y, Is.EqualTo(1f).Within(0.0001f));
                Assert.That(beam.BeamSize.z, Is.EqualTo(1.2f).Within(0.0001f));
                Assert.That(beam.BeamCenter.x, Is.EqualTo(5.75f).Within(0.0001f));
                Assert.That(beam.BeamCenter.y, Is.EqualTo(0.9f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void FollowUpSweep_ScalesTelegraphAndRecovery()
        {
            var enemy = new GameObject("Beam");
            try
            {
                enemy.SetActive(false);
                var profile = enemy.AddComponent<CombatPhaseProfile>();
                var beam = enemy.AddComponent<BeamAttackBehaviour>();
                enemy.SetActive(true);
                profile.Configure(
                    1f,
                    new List<CombatPhaseEntry>
                    {
                        new(CombatPhase.PhaseOne, 1f, 1f, 1f, 1f, 1f, 1, 4, 2, 1, 1),
                    });
                SetPrivate(beam, "telegraphDuration", 1.1f);
                SetPrivate(beam, "activeDuration", 0.35f);
                SetPrivate(beam, "recoveryDuration", 0.7f);
                SetPrivate(beam, "chainScale", 0.4f);
                SetPrivate(beam, "usePhaseSweepCount", true);

                Assert.That(beam.Begin(), Is.True);
                Assert.That(beam.ScheduledTelegraphDuration, Is.EqualTo(1.1f).Within(0.0001f));
                beam.Tick(1.1f);
                beam.Tick(0.35f);
                beam.Tick(0.7f);

                Assert.That(beam.IsRunning, Is.True);
                Assert.That(beam.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(beam.ScheduledTelegraphDuration, Is.EqualTo(0.44f).Within(0.0001f));

                beam.Tick(0.44f);
                beam.Tick(0.35f);
                Assert.That(beam.Phase, Is.EqualTo(AttackExecutionPhase.Recovery));
                Assert.That(beam.Remaining, Is.EqualTo(0.28f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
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
