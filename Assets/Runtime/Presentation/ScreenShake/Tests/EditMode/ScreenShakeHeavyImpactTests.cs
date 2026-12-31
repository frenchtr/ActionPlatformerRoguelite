using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Application.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.ScreenShake.Tests.EditMode
{
    public class ScreenShakeHeavyImpactTests
    {
        [TestCase(CombatMoveId.GroundSlam)]
        [TestCase(CombatMoveId.LeapSlam)]
        [TestCase(CombatMoveId.SlamBarrage)]
        public void ShouldShake_BossSlamActive_IsTrue(CombatMoveId moveId)
        {
            var boss = new GameObject("Boss");
            try
            {
                var source = boss.AddComponent<BossMarker>();
                Assert.That(ScreenShakeHeavyImpact.ShouldShake(Active(moveId, source)), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(boss);
            }
        }

        [TestCase(CombatMoveId.GroundSlam)]
        [TestCase(CombatMoveId.LeapSlam)]
        [TestCase(CombatMoveId.SlamBarrage)]
        public void ShouldShake_EliteSlamActive_IsFalse(CombatMoveId moveId)
        {
            var elite = new GameObject("Elite");
            try
            {
                var source = elite.AddComponent<EliteMarker>();
                Assert.That(ScreenShakeHeavyImpact.ShouldShake(Active(moveId, source)), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(elite);
            }
        }

        [TestCase(CombatMoveId.GroundSlam)]
        [TestCase(CombatMoveId.LeapSlam)]
        [TestCase(CombatMoveId.SlamBarrage)]
        public void ShouldShake_BossSlamTelegraph_IsFalse(CombatMoveId moveId)
        {
            var boss = new GameObject("Boss");
            try
            {
                var source = boss.AddComponent<BossMarker>();
                var signal = new EnemyAttackPhaseSignal
                {
                    MoveId = moveId,
                    Phase = AttackExecutionPhase.Telegraph,
                    Source = source,
                };

                Assert.That(ScreenShakeHeavyImpact.ShouldShake(signal), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(boss);
            }
        }

        [TestCase(CombatMoveId.ChargeAttack)]
        [TestCase(CombatMoveId.BeamAttack)]
        [TestCase(CombatMoveId.Warp)]
        [TestCase(CombatMoveId.MeleeSlash)]
        public void ShouldShake_BossNonSlamActive_IsFalse(CombatMoveId moveId)
        {
            var boss = new GameObject("Boss");
            try
            {
                var source = boss.AddComponent<BossMarker>();
                Assert.That(ScreenShakeHeavyImpact.ShouldShake(Active(moveId, source)), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(boss);
            }
        }

        [Test]
        public void HeavyVelocity_ExceedsStrongestHitImpulse_AndLastsLonger()
        {
            var hit = new ScreenShakeVelocitySettings();
            var intensity = new ScreenShakeIntensitySettings();
            var heavy = new ScreenShakeHeavyImpactSettings();
            var strongestHit = hit.FarthestMagnitude() * intensity.MaxForce;

            Assert.That(heavy.ImpulseDuration, Is.GreaterThan(0.12f));
            Assert.That(heavy.Velocity.NearestMagnitude(), Is.GreaterThan(strongestHit));
        }

        [Test]
        public void AttackTimeline_ActivePhase_PublishesBossSource()
        {
            var boss = new GameObject("Boss");
            try
            {
                var source = boss.AddComponent<BossMarker>();
                var timeline = new AttackTimeline(new TelegraphAttackScheduler(), new HashSet<int>());
                EnemyAttackPhaseSignal published = default;
                var sawActive = false;

                timeline.Host.MinTelegraphDuration = () => 0.25f;
                timeline.Host.MoveId = () => CombatMoveId.GroundSlam;
                timeline.Host.Source = () => source;
                timeline.Host.PhasePublished = signal =>
                {
                    if (signal.Phase != AttackExecutionPhase.Active)
                    {
                        return;
                    }

                    published = signal;
                    sawActive = true;
                };

                timeline.BeginScheduledAttack(0.25f, 0.2f, 0.3f);
                timeline.Tick(0.25f);

                Assert.That(sawActive, Is.True);
                Assert.That(published.Source, Is.SameAs(source));
                Assert.That(ScreenShakeHeavyImpact.ShouldShake(published), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(boss);
            }
        }

        private static EnemyAttackPhaseSignal Active(CombatMoveId moveId, Component source)
        {
            return new EnemyAttackPhaseSignal
            {
                MoveId = moveId,
                Phase = AttackExecutionPhase.Active,
                Source = source,
            };
        }
    }
}
