using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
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
    /// Decides when a chasing enemy is stuck and which ground jump clears the blocker.
    /// </summary>
    public static class StuckEscapePlanner
    {
        public const float MaxJumpUp = 2f;
        public const float StepHeight = 0.5f;
        public const float JumpApex = 2.4f;
        public const float StallSeconds = 0.4f;
        public const float StallMoveEpsilon = 0.2f;
        public const float ElevatedHeight = 1.35f;
        public const float FullHopHangTime = 0.8f;
        public const float HopCooldownSeconds = 0.5f;

        public static StuckAssessment Evaluate(StuckQuery query)
        {
            if (!query.HasPlayerInAggro || !query.Grounded || query.AttackOverrideActive)
            {
                return StuckAssessment.Clear;
            }

            var ceilingBlocks = query.CeilingClearance < JumpApex;
            var stalled = query.StalledSeconds >= StallSeconds && query.MovedTowardGoal < StallMoveEpsilon;
            var onto = CanJumpOnto(query);
            var across = CanJumpAcross(query);
            var over = CanJumpOver(query, stalled);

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
            else
            {
                escape = StuckEscape.None;
            }

            var wouldJump = onto || across || over;
            var blockedWithoutJump = stalled && (query.ObstacleTooTall || (query.HasGap && !query.GapLandingInReach));
            var ceilingClipsAJump = ceilingBlocks && (onto || across || over || query.HasJumpableLip || query.HasLowObstacle || query.HasGap);
            if (!wouldJump && !blockedWithoutJump && !ceilingClipsAJump)
            {
                return StuckAssessment.Clear;
            }

            if (ceilingBlocks)
            {
                escape = StuckEscape.None;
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
    }
}
