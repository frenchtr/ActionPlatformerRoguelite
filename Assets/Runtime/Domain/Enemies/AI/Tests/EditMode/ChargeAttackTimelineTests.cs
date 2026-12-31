using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class ChargeAttackTimelineTests
    {
        [Test]
        public void ActiveDuration_MatchesDistanceOverSpeed()
        {
            Assert.That(ChargeBurstMotion.ResolveActiveDuration(14f, 24f, 1f), Is.EqualTo(14f / 24f).Within(0.0001f));
            Assert.That(ChargeBurstMotion.ResolveActiveDuration(14f, 24f, 1.5f), Is.EqualTo(21f / 24f).Within(0.0001f));

            var enemy = CreateCharge(out var charge, out _, false);
            try
            {
                Assert.That(charge.Begin(), Is.True);
                charge.Tick(1f);
                Assert.That(charge.Phase, Is.EqualTo(AttackExecutionPhase.Active));
                Assert.That(charge.Remaining, Is.EqualTo(14f / 24f).Within(0.0001f));
                Assert.That(charge.ActiveChargeDuration, Is.EqualTo(14f / 24f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ActiveDuration_ScalesWithThePhaseDistance()
        {
            var enemy = CreateCharge(out var charge, out var profile, true);
            try
            {
                profile.Configure(
                    1f,
                    new List<CombatPhaseEntry>
                    {
                        new(CombatPhase.PhaseOne, 1f, 1f, 1f, 1f, 1.5f),
                    });

                Assert.That(charge.Begin(), Is.True);
                charge.Tick(1f);
                Assert.That(charge.Remaining, Is.EqualTo(21f / 24f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void LanePreview_IsNotInTheTrackedSet()
        {
            var enemy = new GameObject("Charge");
            enemy.SetActive(false);
            var visual = enemy.AddComponent<AttackTelegraphVisual>();
            enemy.AddComponent<PlayerTargetSensor>();
            var charge = enemy.AddComponent<ChargeAttackBehaviour>();
            enemy.SetActive(true);
            try
            {
                Assert.That(charge.Begin(), Is.True);
                Assert.That(charge.BodyIndicator, Is.Not.Null);
                Assert.That(charge.LaneIndicator, Is.Not.Null);
                Assert.That(visual.Tracks(charge.BodyIndicator), Is.True);
                Assert.That(visual.Tracks(charge.LaneIndicator), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        private static GameObject CreateCharge(
            out ChargeAttackBehaviour charge,
            out CombatPhaseProfile profile,
            bool withProfile)
        {
            var enemy = new GameObject("Charge");
            enemy.SetActive(false);
            enemy.AddComponent<PlayerTargetSensor>();
            profile = withProfile ? enemy.AddComponent<CombatPhaseProfile>() : null;
            charge = enemy.AddComponent<ChargeAttackBehaviour>();
            enemy.SetActive(true);
            SetPrivate(charge, "telegraphDuration", 1f);
            SetPrivate(charge, "chargeSpeed", 24f);
            SetPrivate(charge, "chargeDistance", 14f);
            SetPrivate(charge, "usePhaseDistanceScale", withProfile);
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
