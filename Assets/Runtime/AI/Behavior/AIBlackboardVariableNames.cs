namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    /// <summary>
    /// Canonical Blackboard variable names shared across AI sensors, nodes, subgraphs, and entity graphs.
    /// </summary>
    public static class AIBlackboardVariableNames
    {
        public const string Self = "Self";
        public const string PlayerTarget = "PlayerTarget";
        public const string HasPlayerTarget = "HasPlayerTarget";
        public const string DistanceToPlayer = "DistanceToPlayer";
        public const string VerticalOffsetToPlayer = "VerticalOffsetToPlayer";
        public const string IsPlayerElevated = "IsPlayerElevated";
        public const string DistanceToFacingWall = "DistanceToFacingWall";
        public const string PlayerCornerednessRatio = "PlayerCornerednessRatio";
        public const string CurrentHealthRatio = "CurrentHealthRatio";
        public const string CurrentCombatPhase = "CurrentCombatPhase";
        public const string CombatPhaseChanged = "CombatPhaseChanged";
        public const string PendingPhaseTransition = "PendingPhaseTransition";
        public const string LastExecutedMove = "LastExecutedMove";
        public const string AggroDetectionRange = "AggroDetectionRange";
        public const string MeleeAttackRange = "MeleeAttackRange";
        public const string LongAttackRange = "LongAttackRange";
        public const string RecoveryRestDuration = "RecoveryRestDuration";
    }
}
