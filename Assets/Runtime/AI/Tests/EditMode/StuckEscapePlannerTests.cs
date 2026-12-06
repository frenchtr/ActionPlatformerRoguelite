using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class StuckEscapePlannerTests
    {
        [Test]
        public void WalkingFreely_IsNotStuck()
        {
            var query = ClearChase();
            query.StalledSeconds = 0f;
            query.MovedTowardGoal = 1.2f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void GapInReach_JumpsAcrossImmediately()
        {
            var query = ClearChase();
            query.HasGap = true;
            query.GapLandingInReach = true;
            query.LandingDistance = 1.5f;
            query.HorizontalReach = 2.8f;
            query.StalledSeconds = 0f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.JumpAcross));
        }

        [Test]
        public void ElevatedLipInsideMeleeX_JumpsOntoImmediately()
        {
            var query = ClearChase();
            query.HasJumpableLip = true;
            query.PlayerHeightAboveFeet = 2f;
            query.LipTopAboveFeet = 2f;
            query.StalledSeconds = 0f;
            query.MovedTowardGoal = 0f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.JumpOnto));
        }

        [Test]
        public void LowFaceAfterStall_JumpsOver()
        {
            var query = StalledAgainstFace(top: 1f);

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.JumpOver));
        }

        [Test]
        public void LowFaceBeforeStall_IsNotStuck()
        {
            var query = StalledAgainstFace(top: 1f);
            query.StalledSeconds = 0.1f;
            query.MovedTowardGoal = 0.5f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void WallTallerThanJump_IsStuckWithNoEscape()
        {
            var query = ClearChase();
            query.StalledSeconds = StuckEscapePlanner.StallSeconds;
            query.MovedTowardGoal = 0.05f;
            query.ObstacleTooTall = true;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void CeilingClipsArc_IsStuckWithNoEscape()
        {
            var query = ClearChase();
            query.HasJumpableLip = true;
            query.PlayerHeightAboveFeet = 2f;
            query.LipTopAboveFeet = 2f;
            query.CeilingClearance = 1f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void Airborne_IsNotStuck()
        {
            var query = ClearChase();
            query.Grounded = false;
            query.HasGap = true;
            query.GapLandingInReach = true;
            query.LandingDistance = 1.5f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void AttackOverride_IsNotStuck()
        {
            var query = StalledAgainstFace(top: 1f);
            query.AttackOverrideActive = true;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void Cooldown_HidesRepeatOfSameEscape()
        {
            var query = StalledAgainstFace(top: 1f);
            query.SuppressedEscape = StuckEscape.JumpOver;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void Cooldown_StillAllowsADifferentEscape()
        {
            var query = ClearChase();
            query.HasGap = true;
            query.GapLandingInReach = true;
            query.LandingDistance = 1.5f;
            query.SuppressedEscape = StuckEscape.JumpOver;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.JumpAcross));
        }

        private static StuckQuery ClearChase()
        {
            return new StuckQuery
            {
                HasPlayerInAggro = true,
                Grounded = true,
                AttackOverrideActive = false,
                StalledSeconds = 0f,
                MovedTowardGoal = 1f,
                HorizontalReach = 2.8f,
                PlayerHeightAboveFeet = 0f,
                CeilingClearance = 6f,
                SuppressedEscape = StuckEscape.None,
            };
        }

        private static StuckQuery StalledAgainstFace(float top)
        {
            var query = ClearChase();
            query.StalledSeconds = StuckEscapePlanner.StallSeconds;
            query.MovedTowardGoal = 0.05f;
            query.HasLowObstacle = true;
            query.ObstacleHasLanding = true;
            query.ObstacleTopAboveFeet = top;
            return query;
        }
    }
}
