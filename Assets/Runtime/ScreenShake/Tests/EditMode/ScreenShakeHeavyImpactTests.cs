using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake.Tests.EditMode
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
