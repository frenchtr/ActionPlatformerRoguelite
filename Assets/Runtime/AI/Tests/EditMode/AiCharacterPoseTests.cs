using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class AiCharacterPoseTests
    {
        [Test]
        public void MeleeTelegraph_SwingsAcrossTheTelegraph()
        {
            var swinging = false;
            var dashing = false;
            var window = 0f;

            AiCharacterPose.Apply(CombatMoveId.MeleeSlash, AttackExecutionPhase.Telegraph, 0.55f, ref swinging, ref dashing, ref window);

            Assert.That(swinging, Is.True);
            Assert.That(dashing, Is.False);
            Assert.That(window, Is.EqualTo(0.55f));
        }

        [Test]
        public void ChargeActive_HoldsTheDashPose()
        {
            var swinging = false;
            var dashing = false;
            var window = 0.2f;

            AiCharacterPose.Apply(CombatMoveId.ChargeAttack, AttackExecutionPhase.Active, 1f, ref swinging, ref dashing, ref window);

            Assert.That(dashing, Is.True);
            Assert.That(swinging, Is.False);
            Assert.That(window, Is.EqualTo(0.2f));
        }

        [Test]
        public void ChargeTelegraph_WindsUpInsteadOfDashing()
        {
            var swinging = false;
            var dashing = false;
            var window = 0f;

            AiCharacterPose.Apply(CombatMoveId.ChargeAttack, AttackExecutionPhase.Telegraph, 1f, ref swinging, ref dashing, ref window);

            Assert.That(swinging, Is.True);
            Assert.That(dashing, Is.False);
            Assert.That(window, Is.EqualTo(1f));
        }

        [Test]
        public void LeapActive_LeavesThePoseToTheAirborneBlend()
        {
            var swinging = false;
            var dashing = false;
            var window = 0.4f;

            AiCharacterPose.Apply(CombatMoveId.LeapSlam, AttackExecutionPhase.Active, 0.8f, ref swinging, ref dashing, ref window);

            Assert.That(swinging, Is.False);
            Assert.That(dashing, Is.False);
            Assert.That(window, Is.EqualTo(0.4f));
        }

        [Test]
        public void Idle_ContributesNothing()
        {
            var swinging = false;
            var dashing = false;
            var window = 0.08f;

            AiCharacterPose.Apply(CombatMoveId.GroundSlam, AttackExecutionPhase.Idle, 0.5f, ref swinging, ref dashing, ref window);

            Assert.That(swinging, Is.False);
            Assert.That(dashing, Is.False);
            Assert.That(window, Is.EqualTo(0.08f));
        }
    }
}
