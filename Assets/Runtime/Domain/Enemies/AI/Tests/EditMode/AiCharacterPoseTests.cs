using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class AiCharacterPoseTests
    {
        [Test]
        public void MeleeTelegraph_SwingsAcrossTheTimeLeftUntilImpact()
        {
            var swinging = false;
            var dashing = false;
            var timing = default(SwingTiming);

            AiCharacterPose.Apply(CombatMoveId.MeleeSlash, AttackExecutionPhase.Telegraph, 0.55f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.True);
            Assert.That(dashing, Is.False);
            Assert.That(timing.Supplied, Is.True);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0.55f));
            Assert.That(timing.FollowThrough, Is.EqualTo(0f));
        }

        [Test]
        public void MeleeActive_FollowsThroughTheHitAndRecovery()
        {
            var swinging = false;
            var dashing = false;
            var timing = default(SwingTiming);

            AiCharacterPose.Apply(CombatMoveId.MeleeSlash, AttackExecutionPhase.Active, 0.2f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.True);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0f));
            Assert.That(timing.FollowThrough, Is.EqualTo(0.5f));
        }

        [Test]
        public void MeleeRecovery_PlaysTheRemainderOfTheClip()
        {
            var swinging = false;
            var dashing = false;
            var timing = default(SwingTiming);

            AiCharacterPose.Apply(CombatMoveId.MeleeSlash, AttackExecutionPhase.Recovery, 0.3f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.True);
            Assert.That(timing.FollowThrough, Is.EqualTo(0.3f));
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0f));
        }

        [Test]
        public void ChargeActive_HoldsTheDashPose()
        {
            var swinging = false;
            var dashing = false;
            var timing = SwingTiming.Approach(0.2f);

            AiCharacterPose.Apply(CombatMoveId.ChargeAttack, AttackExecutionPhase.Active, 1f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(dashing, Is.True);
            Assert.That(swinging, Is.False);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0.2f));
        }

        [Test]
        public void ChargeTelegraph_WindsUpInsteadOfDashing()
        {
            var swinging = false;
            var dashing = false;
            var timing = default(SwingTiming);

            AiCharacterPose.Apply(CombatMoveId.ChargeAttack, AttackExecutionPhase.Telegraph, 1f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.True);
            Assert.That(dashing, Is.False);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(1f));
            Assert.That(timing.FollowThrough, Is.EqualTo(0f));
        }

        [Test]
        public void LeapActive_LeavesThePoseToTheAirborneBlend()
        {
            var swinging = false;
            var dashing = false;
            var timing = SwingTiming.Approach(0.4f);

            AiCharacterPose.Apply(CombatMoveId.LeapSlam, AttackExecutionPhase.Active, 0.8f, 0.2f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.False);
            Assert.That(dashing, Is.False);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0.4f));
        }

        [Test]
        public void Idle_ContributesNothing()
        {
            var swinging = false;
            var dashing = false;
            var timing = SwingTiming.Approach(0.08f);

            AiCharacterPose.Apply(CombatMoveId.GroundSlam, AttackExecutionPhase.Idle, 0.5f, 0.3f, ref swinging, ref dashing, ref timing);

            Assert.That(swinging, Is.False);
            Assert.That(dashing, Is.False);
            Assert.That(timing.SecondsUntilImpact, Is.EqualTo(0.08f));
        }
    }
}
