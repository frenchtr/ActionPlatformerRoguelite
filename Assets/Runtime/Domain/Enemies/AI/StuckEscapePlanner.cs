using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Plain inputs for <see cref="StuckEscapePlanner"/>. Geometry flags come from a probe;
    /// progress flags come from how far the enemy has moved toward its chase goal.
    /// </summary>
    public struct StuckQuery
    {
        public bool HasPlayerInAggro;
        public bool Grounded;
        public bool AttackOverrideActive;
        public float StalledSeconds;
        public float MovedTowardGoal;
        public float HorizontalReach;
        public float PlayerHeightAboveFeet;
        public bool HasLowObstacle;
        public float ObstacleTopAboveFeet;
        public bool ObstacleHasLanding;
        public bool ObstacleTooTall;
        public bool HasGap;
        public bool GapLandingInReach;
        public float LandingDistance;
        public bool HasJumpableLip;
        public float LipTopAboveFeet;
        public float CeilingClearance;
        public float LandingRise;
        public float BodyHeight;
        public StuckEscape SuppressedEscape;
    }

    /// <summary>
    /// Blackboard result: the enemy is blocked, and which jump (if any) gets it out.
    /// </summary>
    public readonly struct StuckAssessment
    {
        public StuckAssessment(bool isStuck, StuckEscape escape)
        {
            this.IsStuck = isStuck;
            this.Escape = escape;
        }

        public bool IsStuck { get; }

        public StuckEscape Escape { get; }

        public static StuckAssessment Clear => new StuckAssessment(false, StuckEscape.None);
    }

    /// <summary>
    /// Decides when a chasing enemy is stuck and which jump or climb clears the blocker.
    /// Ground hops are preferred. A double jump is next, then a wall climb. An arc that
    /// would put the body through the ceiling is refused.
    /// </summary>
    public static class StuckEscapePlanner
    {
        public const float MaxJumpUp = 2f;
        public const float DoubleJumpUp = 4f;
        public const float DoubleJumpHeadroom = 0.45f;
        public const float ClimbHeadroom = 0.2f;
        public const float StepHeight = 0.5f;
        public const float JumpApex = 2.4f;
        public const float DefaultBodyHeight = 1.4f;
        public const float StallSeconds = 0.4f;
        public const float StallMoveEpsilon = 0.2f;
        public const float ElevatedHeight = 1.35f;
        public const float FullHopHangTime = 0.8f;
        public const float HopCooldownSeconds = 0.5f;

        public static float FeetClearance(StuckQuery query)
        {
            var body = query.BodyHeight > 0.01f ? query.BodyHeight : DefaultBodyHeight;
            var headPastRay = body - 0.2f;
            if (headPastRay < 0f)
            {
                headPastRay = 0f;
            }

            return query.CeilingClearance - headPastRay;
        }

        public static StuckAssessment Evaluate(StuckQuery query)
        {
            if (!query.HasPlayerInAggro || !query.Grounded || query.AttackOverrideActive)
            {
                return StuckAssessment.Clear;
            }

            var stalled = query.StalledSeconds >= StallSeconds && query.MovedTowardGoal < StallMoveEpsilon;
            var singleFits = FeetClearance(query) >= JumpApex;
            var onto = singleFits && CanJumpOnto(query);
            var across = singleFits && CanJumpAcross(query);
            var over = singleFits && CanJumpOver(query, stalled);
            var doubleJump = CanDoubleJump(query, stalled);
            var climb = CanWallClimb(query, stalled);

            StuckEscape escape;
            if (onto)
            {
                escape = StuckEscape.JumpOnto;
            }
            else if (across)
            {
                escape = StuckEscape.JumpAcross;
            }
            else if (over)
            {
                escape = StuckEscape.JumpOver;
            }
            else if (doubleJump)
            {
                escape = StuckEscape.DoubleJump;
            }
            else if (climb)
            {
                escape = StuckEscape.WallClimb;
            }
            else
            {
                escape = StuckEscape.None;
            }

            var wouldEscape = escape != StuckEscape.None;
            var blockedWithoutJump = stalled
                && !wouldEscape
                && (query.ObstacleTooTall || (query.HasGap && !query.GapLandingInReach));
            var singleCandidate = CanJumpOnto(query)
                || CanJumpAcross(query)
                || CanJumpOver(query, stalled)
                || query.HasJumpableLip
                || query.HasLowObstacle
                || query.HasGap;
            var ceilingClipsAJump = !singleFits && !wouldEscape && singleCandidate;
            if (!wouldEscape && !blockedWithoutJump && !ceilingClipsAJump)
            {
                return StuckAssessment.Clear;
            }

            if (escape != StuckEscape.None && escape == query.SuppressedEscape)
            {
                escape = StuckEscape.None;
            }

            return new StuckAssessment(true, escape);
        }

        private static bool CanJumpOnto(StuckQuery query)
        {
            return query.HasJumpableLip
                && query.PlayerHeightAboveFeet >= ElevatedHeight
                && query.LipTopAboveFeet > StepHeight
                && query.LipTopAboveFeet <= MaxJumpUp;
        }

        private static bool CanJumpAcross(StuckQuery query)
        {
            return query.HasGap
                && query.GapLandingInReach
                && query.LandingRise <= MaxJumpUp
                && query.LandingDistance > 0.05f
                && query.LandingDistance <= query.HorizontalReach;
        }

        private static bool CanJumpOver(StuckQuery query, bool stalled)
        {
            return stalled
                && query.HasLowObstacle
                && query.ObstacleHasLanding
                && query.ObstacleTopAboveFeet > StepHeight
                && query.ObstacleTopAboveFeet <= MaxJumpUp;
        }

        private static bool CanDoubleJump(StuckQuery query, bool stalled)
        {
            if (!query.ObstacleHasLanding)
            {
                return false;
            }

            var top = query.ObstacleTopAboveFeet;
            if (top <= MaxJumpUp || top > DoubleJumpUp)
            {
                return false;
            }

            var gapUp = query.HasGap
                && query.GapLandingInReach
                && query.LandingRise > MaxJumpUp
                && query.LandingRise <= DoubleJumpUp;
            var wantsHeight = gapUp || stalled || query.PlayerHeightAboveFeet >= ElevatedHeight;
            if (!wantsHeight)
            {
                return false;
            }

            return FeetClearance(query) >= top + DoubleJumpHeadroom;
        }

        private static bool CanWallClimb(StuckQuery query, bool stalled)
        {
            if (!stalled || !query.ObstacleHasLanding)
            {
                return false;
            }

            var top = query.ObstacleTopAboveFeet;
            if (top <= DoubleJumpUp)
            {
                return false;
            }

            return FeetClearance(query) >= top + ClimbHeadroom;
        }
    }
}
