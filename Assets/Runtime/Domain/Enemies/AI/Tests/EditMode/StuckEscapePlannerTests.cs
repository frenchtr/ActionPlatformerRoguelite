using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;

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

        [Test]
        public void StalledThreeHighFace_DoubleJumps()
        {
            var query = StalledAgainstTallFace(top: 3f);

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.DoubleJump));
        }

        [Test]
        public void ThreeHighFaceBeforeStall_IsNotStuck()
        {
            var query = StalledAgainstTallFace(top: 3f);
            query.StalledSeconds = 0f;
            query.MovedTowardGoal = 1f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void ElevatedThreeHighLip_DoubleJumpsImmediately()
        {
            var query = StalledAgainstTallFace(top: 3f);
            query.StalledSeconds = 0f;
            query.MovedTowardGoal = 1f;
            query.PlayerHeightAboveFeet = 2f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.DoubleJump));
        }

        [Test]
        public void ThreeHighFaceUnderLowCeiling_IsStuckWithNoEscape()
        {
            var query = StalledAgainstTallFace(top: 3f);
            query.CeilingClearance = 3.2f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void FourHighPlatformInMinimumArena_DoesNotHopOut()
        {
            var query = StalledAgainstTallFace(top: 4f);
            query.CeilingClearance = 4f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void StalledFaceAboveDoubleJump_WallClimbs()
        {
            var query = StalledAgainstTallFace(top: 5f);
            query.CeilingClearance = 8f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.WallClimb));
        }

        [Test]
        public void TallFaceBeforeStall_DoesNotClimb()
        {
            var query = StalledAgainstTallFace(top: 5f);
            query.StalledSeconds = 0f;
            query.MovedTowardGoal = 1f;
            query.CeilingClearance = 8f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.False);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void GapUpToThree_DoubleJumpsInsteadOfAcross()
        {
            var query = ClearChase();
            query.HasGap = true;
            query.GapLandingInReach = true;
            query.LandingDistance = 1.5f;
            query.LandingRise = 3f;
            query.ObstacleHasLanding = true;
            query.ObstacleTopAboveFeet = 3f;
            query.ObstacleTooTall = true;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.DoubleJump));
        }

        [Test]
        public void BossBody_StillGroundJumpsALowFace()
        {
            var query = StalledAgainstFace(top: 1.5f);
            query.BodyHeight = 2.4f;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.JumpOver));
        }

        [Test]
        public void BossBody_SkipsDoubleJumpThatClipsItsHead()
        {
            var query = StalledAgainstTallFace(top: 3f);
            query.BodyHeight = 2.4f;
            query.CeilingClearance = 5f;

            var small = StalledAgainstTallFace(top: 3f);
            small.CeilingClearance = 5f;

            var boss = StuckEscapePlanner.Evaluate(query);
            var horde = StuckEscapePlanner.Evaluate(small);

            Assert.That(horde.Escape, Is.EqualTo(StuckEscape.DoubleJump));
            Assert.That(boss.IsStuck, Is.True);
            Assert.That(boss.Escape, Is.EqualTo(StuckEscape.None));
        }

        [Test]
        public void Cooldown_HidesRepeatDoubleJump()
        {
            var query = StalledAgainstTallFace(top: 3f);
            query.SuppressedEscape = StuckEscape.DoubleJump;

            var result = StuckEscapePlanner.Evaluate(query);

            Assert.That(result.IsStuck, Is.True);
            Assert.That(result.Escape, Is.EqualTo(StuckEscape.None));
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
                BodyHeight = StuckEscapePlanner.DefaultBodyHeight,
                SuppressedEscape = StuckEscape.None,
            };
        }

        private static StuckQuery StalledAgainstTallFace(float top)
        {
            var query = ClearChase();
            query.StalledSeconds = StuckEscapePlanner.StallSeconds;
            query.MovedTowardGoal = 0.05f;
            query.ObstacleHasLanding = true;
            query.ObstacleTooTall = true;
            query.ObstacleTopAboveFeet = top;
            return query;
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
