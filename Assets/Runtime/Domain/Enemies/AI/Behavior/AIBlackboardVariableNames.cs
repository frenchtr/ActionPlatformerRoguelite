namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// Canonical Blackboard variable names shared across AI sensors, nodes, subgraphs, and entity graphs.
    /// </summary>
    public static class AIBlackboardVariableNames
    {
        public const string Self = "Self";

        // Target & spatial sensors
        public const string PlayerTarget = "PlayerTarget";
        public const string HasPlayerTarget = "HasPlayerTarget";
        public const string DistanceToPlayer = "DistanceToPlayer";
        public const string VerticalOffsetToPlayer = "VerticalOffsetToPlayer";
        public const string IsPlayerElevated = "IsPlayerElevated";
        public const string IsStuck = "IsStuck";
        public const string StuckEscape = "StuckEscape";
        public const string DistanceToFacingWall = "DistanceToFacingWall";
        public const string PlayerCornerednessRatio = "PlayerCornerednessRatio";

        // Health & phase sensors
        public const string CurrentHealthRatio = "CurrentHealthRatio";
        public const string CurrentCombatPhase = "CurrentCombatPhase";
        public const string CombatPhaseChanged = "CombatPhaseChanged";
        public const string PendingPhaseTransition = "PendingPhaseTransition";

        // Execution memory
        public const string LastExecutedVerb = "LastExecutedVerb";

        // Instance configuration
        public const string BrainGraph = "BrainGraph";
        public const string PhaseTransitionVerb = "PhaseTransitionVerb";
        public const string IdleVerb = "IdleVerb";
        public const string SupportVerb = "SupportVerb";
        public const string DetonateVerb = "DetonateVerb";
        public const string AggroDetectionRange = "AggroDetectionRange";
        public const string MeleeAttackRange = "MeleeAttackRange";
        public const string LongAttackRange = "LongAttackRange";
        public const string LowHealthThreshold = "LowHealthThreshold";
        public const string RecoveryRestDuration = "RecoveryRestDuration";

        // Squad state
        public const string HasAttackToken = "HasAttackToken";
        public const string AssignedSlotOffset = "AssignedSlotOffset";
        public const string LivingAllyCount = "LivingAllyCount";
        public const string LowestAllyHealthRatio = "LowestAllyHealthRatio";
        public const string SupportTarget = "SupportTarget";
    }
}
