#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using Unity.Behavior;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AI
{
    /// <summary>
    /// Programmatically authors and compiles the modular Behavior Graph assets, shared
    /// blackboard schema, reusable subgraphs, and enemy/elite/boss root graphs.
    /// </summary>
    public static class AIGraphBuilder
    {
        public const string GraphsDirectory = "Assets/Runtime/AI/Graphs";
        public const string EventChannelAssetPath = "Assets/Runtime/AI/Graphs/CombatPhaseChangedEventChannel.asset";
        public const string SharedBlackboardAssetPath = "Assets/Runtime/AI/Graphs/AICombatBlackboard.asset";

        public const string EngageMeleeSubgraphPath = "Assets/Runtime/AI/Graphs/EngageMeleeSubgraph.asset";
        public const string CloseQuartersPunishSubgraphPath = "Assets/Runtime/AI/Graphs/CloseQuartersPunishSubgraph.asset";
        public const string GapCloseTacticsSubgraphPath = "Assets/Runtime/AI/Graphs/GapCloseTacticsSubgraph.asset";
        public const string RangedPressureSubgraphPath = "Assets/Runtime/AI/Graphs/RangedPressureSubgraph.asset";

        public const string PatrolEnemyGraphPath = "Assets/Runtime/Enemy/PatrolSlashEnemyGraph.asset";
        public const string EliteGraphPath = "Assets/Runtime/Elite/EliteCombatGraph.asset";
        public const string BossGraphPath = "Assets/Runtime/Boss/BossCombat.asset";

        [MenuItem("Tools/AI/Rebuild All AI Graphs")]
        public static void BuildAllMenu()
        {
            var summary = BuildAll();
            Debug.Log($"[AIGraphBuilder] {summary}");
        }

        public static void BuildAllFromBatch()
        {
            var summary = BuildAll();
            Debug.Log($"[AIGraphBuilder] {summary}");
        }

        public static string BuildAll()
        {
            EnsureDirectory(GraphsDirectory);
            EnsureDirectory("Assets/Runtime/Enemy");
            EnsureDirectory("Assets/Runtime/Elite");
            EnsureDirectory("Assets/Runtime/Boss");

            var eventChannel = EnsureEventChannelAsset();
            var sharedBlackboard = BuildSharedBlackboard(eventChannel);

            var engageMelee = BuildEngageMeleeSubgraph(sharedBlackboard);
            var closeQuarters = BuildCloseQuartersPunishSubgraph(sharedBlackboard);
            var gapClose = BuildGapCloseTacticsSubgraph(sharedBlackboard);
            var rangedPressure = BuildRangedPressureSubgraph(sharedBlackboard);

            var patrolGraph = BuildPatrolEnemyGraph(sharedBlackboard, engageMelee);
            var eliteGraph = BuildEliteCombatGraph(sharedBlackboard, closeQuarters, gapClose, engageMelee);
            var bossGraph = BuildBossCombatGraph(sharedBlackboard, rangedPressure, closeQuarters, gapClose, engageMelee);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return
                $"Built Blackboard + 4 Subgraphs + 3 Entity Graphs: " +
                $"EngageMelee={engageMelee.Runtime.name}, " +
                $"CloseQuarters={closeQuarters.Runtime.name}, " +
                $"GapClose={gapClose.Runtime.name}, " +
                $"RangedPressure={rangedPressure.Runtime.name}, " +
                $"Patrol={patrolGraph.Runtime.name}, " +
                $"Elite={eliteGraph.Runtime.name}, " +
                $"Boss={bossGraph.Runtime.name}";
        }

        private static CombatPhaseChangedEventChannel EnsureEventChannelAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CombatPhaseChangedEventChannel>(EventChannelAssetPath);
            if (existing != null)
            {
                return existing;
            }

            var created = ScriptableObject.CreateInstance<CombatPhaseChangedEventChannel>();
            created.name = "CombatPhaseChangedEventChannel";
            AssetDatabase.CreateAsset(created, EventChannelAssetPath);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
        }

        private static ScriptableObject BuildSharedBlackboard(CombatPhaseChangedEventChannel defaultEventChannel)
        {
            AssetDatabase.DeleteAsset(SharedBlackboardAssetPath);

            var bbType = FindRequiredType("Unity.Behavior.BehaviorBlackboardAuthoringAsset");
            var blackboard = ScriptableObject.CreateInstance(bbType);
            blackboard.name = "AICombatBlackboard";
            AssetDatabase.CreateAsset(blackboard, SharedBlackboardAssetPath);

            AddSharedVariable<GameObject>(blackboard, AIBlackboardVariableNames.PlayerTarget, null);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.HasPlayerTarget, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.DistanceToPlayer, 999f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.VerticalOffsetToPlayer, 0f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.IsPlayerElevated, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.DistanceToFacingWall, 999f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.PlayerCornerednessRatio, 0f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CurrentHealthRatio, 1f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CurrentCombatPhase, CombatPhase.PhaseOne);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CombatPhaseChanged, defaultEventChannel);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.PendingPhaseTransition, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LastExecutedMove, CombatMoveId.None);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.AggroDetectionRange, 12f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.MeleeAttackRange, 3f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LongAttackRange, 9f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.RecoveryRestDuration, 1f);

            InvokeMethod(blackboard, "SetAssetDirty", true);
            InvokeMethod(blackboard, "RebuildAndSave");
            EditorUtility.SetDirty(blackboard);
            AssetDatabase.SaveAssets();
            return blackboard;
        }

        private static BuiltGraph BuildEngageMeleeSubgraph(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(EngageMeleeSubgraphPath, "EngageMeleeSubgraph", sharedBlackboard, repeatStart: false, exposeSelf: true);

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var seqOut = GetDefaultOutputPort(seq);

            // [0] Chase player into MeleeAttackRange (aborts if player leaves AggroDetectionRange).
            var chase = g.CreateAction(typeof(ChasePlayerAction), new Vector2(560f, -80f), seqOut);
            g.LinkField(chase, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(chase, "StopDistance", AIBlackboardVariableNames.MeleeAttackRange);
            g.LinkField(chase, "MaxChaseDistance", AIBlackboardVariableNames.AggroDetectionRange);

            // [1] Guarded melee slash if in range and entity has MeleeSlashBehaviour.
            var guard = g.CreateConditionalGuard(new Vector2(880f, -80f), seqOut, "None", requiresAll: true);
            g.AddCondition(guard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToPlayer);
                g.SetConditionLocalFloat(c, "MinDistance", 0f);
                g.LinkConditionField(c, "MaxDistance", AIBlackboardVariableNames.MeleeAttackRange);
            });
            g.AddCondition(guard, typeof(HasBehaviourCapabilityCondition), c =>
            {
                g.LinkConditionField(c, "Self", AIBlackboardVariableNames.Self);
                g.SetConditionLocalEnum(c, "Move", CombatMoveId.MeleeSlash);
            });

            var attackSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(880f, 120f), GetDefaultOutputPort(guard));
            var attackSeqOut = GetDefaultOutputPort(attackSeq);

            var face = g.CreateAction(typeof(FacePlayerAction), new Vector2(880f, 300f), attackSeqOut);
            g.LinkField(face, "Self", AIBlackboardVariableNames.Self);

            var slash = g.CreateAction(typeof(MeleeSlashAction), new Vector2(1200f, 300f), attackSeqOut);
            g.LinkField(slash, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(slash, "LastExecutedMove", AIBlackboardVariableNames.LastExecutedMove);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildCloseQuartersPunishSubgraph(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(CloseQuartersPunishSubgraphPath, "CloseQuartersPunishSubgraph", sharedBlackboard, repeatStart: false, exposeSelf: true);

            var rangeGuard = g.CreateConditionalGuard(new Vector2(280f, 0f), g.StartOutputPort, "None", requiresAll: true);
            g.AddCondition(rangeGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToPlayer);
                g.SetConditionLocalFloat(c, "MinDistance", 0f);
                g.LinkConditionField(c, "MaxDistance", AIBlackboardVariableNames.MeleeAttackRange);
            });

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(560f, 0f), GetDefaultOutputPort(rangeGuard));
            var selOut = GetDefaultOutputPort(selector);

            // [0] GroundSlam (if capable and not last move)
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 200f, y: 200f,
                moveId: CombatMoveId.GroundSlam,
                actionType: typeof(GroundSlamAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [1] Warp escape (if capable, not last move, and facing wall <= 3.5)
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 540f, y: 200f,
                moveId: CombatMoveId.Warp,
                actionType: typeof(WarpAction),
                checkNotLastMove: true,
                extraConditions: guard =>
                {
                    g.AddCondition(guard, typeof(DistanceInRangeCondition), c =>
                    {
                        g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToFacingWall);
                        g.SetConditionLocalFloat(c, "MinDistance", 0f);
                        g.SetConditionLocalFloat(c, "MaxDistance", 3.5f);
                    });
                });

            // [2] MeleeSlash (if capable and not last move)
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 880f, y: 200f,
                moveId: CombatMoveId.MeleeSlash,
                actionType: typeof(MeleeSlashAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [3] MeleeSlash fallback (if capable, even if repeated)
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 1220f, y: 200f,
                moveId: CombatMoveId.MeleeSlash,
                actionType: typeof(MeleeSlashAction),
                checkNotLastMove: false,
                extraConditions: null);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildGapCloseTacticsSubgraph(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(GapCloseTacticsSubgraphPath, "GapCloseTacticsSubgraph", sharedBlackboard, repeatStart: false, exposeSelf: true);

            var rangeGuard = g.CreateConditionalGuard(new Vector2(280f, 0f), g.StartOutputPort, "None", requiresAll: true);
            g.AddCondition(rangeGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToPlayer);
                g.LinkConditionField(c, "MinDistance", AIBlackboardVariableNames.MeleeAttackRange);
                g.LinkConditionField(c, "MaxDistance", AIBlackboardVariableNames.LongAttackRange);
            });

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(560f, 0f), GetDefaultOutputPort(rangeGuard));
            var selOut = GetDefaultOutputPort(selector);

            // [0] Elevated player -> LeapSlam
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 200f, y: 200f,
                moveId: CombatMoveId.LeapSlam,
                actionType: typeof(LeapSlamAction),
                checkNotLastMove: true,
                extraConditions: guard =>
                {
                    g.AddCondition(guard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
                    {
                        g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.IsPlayerElevated, ConditionOperator.Equal, true);
                    });
                });

            // [1] Open runway -> ChargeAttack
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 540f, y: 200f,
                moveId: CombatMoveId.ChargeAttack,
                actionType: typeof(ChargeAttackAction),
                checkNotLastMove: true,
                extraConditions: guard =>
                {
                    g.AddCondition(guard, typeof(DistanceInRangeCondition), c =>
                    {
                        g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToFacingWall);
                        g.SetConditionLocalFloat(c, "MinDistance", 3.0f);
                        g.SetConditionLocalFloat(c, "MaxDistance", 999f);
                    });
                });

            // [2] LeapSlam fallback
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 880f, y: 200f,
                moveId: CombatMoveId.LeapSlam,
                actionType: typeof(LeapSlamAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [3] Warp fallback
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 1220f, y: 200f,
                moveId: CombatMoveId.Warp,
                actionType: typeof(WarpAction),
                checkNotLastMove: true,
                extraConditions: null);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildRangedPressureSubgraph(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(RangedPressureSubgraphPath, "RangedPressureSubgraph", sharedBlackboard, repeatStart: false, exposeSelf: true);

            var rangeGuard = g.CreateConditionalGuard(new Vector2(280f, 0f), g.StartOutputPort, "None", requiresAll: true);
            g.AddCondition(rangeGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToPlayer);
                g.LinkConditionField(c, "MinDistance", AIBlackboardVariableNames.LongAttackRange);
                g.SetConditionLocalFloat(c, "MaxDistance", 999f);
            });

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(560f, 0f), GetDefaultOutputPort(rangeGuard));
            var selOut = GetDefaultOutputPort(selector);

            // [0] BeamAttack
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 200f, y: 200f,
                moveId: CombatMoveId.BeamAttack,
                actionType: typeof(BeamAttackAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [1] SlamBarrage
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 540f, y: 200f,
                moveId: CombatMoveId.SlamBarrage,
                actionType: typeof(SlamBarrageAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [2] Warp
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 880f, y: 200f,
                moveId: CombatMoveId.Warp,
                actionType: typeof(WarpAction),
                checkNotLastMove: true,
                extraConditions: null);

            // [3] LeapSlam
            AddFaceAndCombatMoveBranch(
                g, selOut, x: 1220f, y: 200f,
                moveId: CombatMoveId.LeapSlam,
                actionType: typeof(LeapSlamAction),
                checkNotLastMove: true,
                extraConditions: null);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildPatrolEnemyGraph(ScriptableObject sharedBlackboard, BuiltGraph engageMelee)
        {
            var g = BeginGraph(PatrolEnemyGraphPath, "PatrolSlashEnemyGraph", sharedBlackboard, repeatStart: true, exposeSelf: false);

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] Combat branch (aborts Patrol the instant player enters aggro range).
            var aggroGuard = g.CreateConditionalGuard(new Vector2(200f, 200f), selOut, "LowerPriority", requiresAll: true);
            g.AddCondition(aggroGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.HasPlayerTarget, ConditionOperator.Equal, true);
            });
            g.AddCondition(aggroGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToPlayer);
                g.SetConditionLocalFloat(c, "MinDistance", 0f);
                g.LinkConditionField(c, "MaxDistance", AIBlackboardVariableNames.AggroDetectionRange);
            });

            var combatSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(200f, 380f), GetDefaultOutputPort(aggroGuard));
            var combatSeqOut = GetDefaultOutputPort(combatSeq);

            g.CreateSubgraphNode(new Vector2(120f, 560f), combatSeqOut, engageMelee);

            var rest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(440f, 560f), combatSeqOut);
            g.LinkField(rest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // [1] Idle patrol
            var patrol = g.CreateAction(typeof(PatrolAction), new Vector2(680f, 200f), selOut);
            g.LinkField(patrol, "Self", AIBlackboardVariableNames.Self);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildEliteCombatGraph(
            ScriptableObject sharedBlackboard,
            BuiltGraph closeQuarters,
            BuiltGraph gapClose,
            BuiltGraph engageMelee)
        {
            var g = BeginGraph(EliteGraphPath, "EliteCombatGraph", sharedBlackboard, repeatStart: true, exposeSelf: false);

            // Root 1: StartOnEvent(CombatPhaseChanged) -> Set PendingPhaseTransition = true
            var eventRoot = g.CreateStartOnEvent(new Vector2(-360f, 0f), AIBlackboardVariableNames.CombatPhaseChanged);
            g.CreateSetVariableBoolAction(new Vector2(-360f, 180f), GetDefaultOutputPort(eventRoot), AIBlackboardVariableNames.PendingPhaseTransition, true);

            // Root 2: OnStart(Repeat=true) -> Selector
            var rootSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var rootSelOut = GetDefaultOutputPort(rootSelector);

            // [0] Phase transition interrupt (LowerPriority) -> Clear flag -> Face -> LeapSlam -> Rest
            var phaseGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            g.AddCondition(phaseGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.PendingPhaseTransition, ConditionOperator.Equal, true);
            });

            var phaseSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(0f, 380f), GetDefaultOutputPort(phaseGuard));
            var phaseSeqOut = GetDefaultOutputPort(phaseSeq);
            g.CreateSetVariableBoolAction(new Vector2(-240f, 560f), phaseSeqOut, AIBlackboardVariableNames.PendingPhaseTransition, false);
            var phaseFace = g.CreateAction(typeof(FacePlayerAction), new Vector2(60f, 560f), phaseSeqOut);
            g.LinkField(phaseFace, "Self", AIBlackboardVariableNames.Self);
            var phaseLeap = g.CreateAction(typeof(LeapSlamAction), new Vector2(360f, 560f), phaseSeqOut);
            g.LinkField(phaseLeap, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(phaseLeap, "LastExecutedMove", AIBlackboardVariableNames.LastExecutedMove);
            var phaseRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(660f, 560f), phaseSeqOut);
            g.LinkField(phaseRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // [1] Active combat loop (LowerPriority)
            var activeGuard = g.CreateConditionalGuard(new Vector2(680f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            g.AddCondition(activeGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.HasPlayerTarget, ConditionOperator.Equal, true);
            });

            var combatSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(680f, 380f), GetDefaultOutputPort(activeGuard));
            var combatSeqOut = GetDefaultOutputPort(combatSeq);

            var tacticSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(560f, 560f), combatSeqOut);
            var tacticSelOut = GetDefaultOutputPort(tacticSelector);
            g.CreateSubgraphNode(new Vector2(320f, 740f), tacticSelOut, closeQuarters);
            g.CreateSubgraphNode(new Vector2(640f, 740f), tacticSelOut, gapClose);
            g.CreateSubgraphNode(new Vector2(960f, 740f), tacticSelOut, engageMelee);

            var combatRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(1100f, 560f), combatSeqOut);
            g.LinkField(combatRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // [2] Idle wait while waiting for encounter activation
            var idleWait = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(1280f, 200f), rootSelOut);
            g.SetNodeLocalFloat(idleWait, "Duration", 0.1f);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildBossCombatGraph(
            ScriptableObject sharedBlackboard,
            BuiltGraph rangedPressure,
            BuiltGraph closeQuarters,
            BuiltGraph gapClose,
            BuiltGraph engageMelee)
        {
            var g = BeginGraph(BossGraphPath, "BossCombat", sharedBlackboard, repeatStart: true, exposeSelf: false);

            // Root 1: StartOnEvent(CombatPhaseChanged) -> Set PendingPhaseTransition = true
            var eventRoot = g.CreateStartOnEvent(new Vector2(-360f, 0f), AIBlackboardVariableNames.CombatPhaseChanged);
            g.CreateSetVariableBoolAction(new Vector2(-360f, 180f), GetDefaultOutputPort(eventRoot), AIBlackboardVariableNames.PendingPhaseTransition, true);

            // Root 2: OnStart(Repeat=true) -> Selector
            var rootSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var rootSelOut = GetDefaultOutputPort(rootSelector);

            // [0] Phase transition interrupt (LowerPriority) -> Clear flag -> Face -> SlamBarrage -> Rest
            var phaseGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            g.AddCondition(phaseGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.PendingPhaseTransition, ConditionOperator.Equal, true);
            });

            var phaseSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(0f, 380f), GetDefaultOutputPort(phaseGuard));
            var phaseSeqOut = GetDefaultOutputPort(phaseSeq);
            g.CreateSetVariableBoolAction(new Vector2(-240f, 560f), phaseSeqOut, AIBlackboardVariableNames.PendingPhaseTransition, false);
            var phaseFace = g.CreateAction(typeof(FacePlayerAction), new Vector2(60f, 560f), phaseSeqOut);
            g.LinkField(phaseFace, "Self", AIBlackboardVariableNames.Self);
            var phaseBarrage = g.CreateAction(typeof(SlamBarrageAction), new Vector2(360f, 560f), phaseSeqOut);
            g.LinkField(phaseBarrage, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(phaseBarrage, "LastExecutedMove", AIBlackboardVariableNames.LastExecutedMove);
            var phaseRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(660f, 560f), phaseSeqOut);
            g.LinkField(phaseRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // [1] Active combat loop (LowerPriority)
            var activeGuard = g.CreateConditionalGuard(new Vector2(680f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            g.AddCondition(activeGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, AIBlackboardVariableNames.HasPlayerTarget, ConditionOperator.Equal, true);
            });

            var combatSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(680f, 380f), GetDefaultOutputPort(activeGuard));
            var combatSeqOut = GetDefaultOutputPort(combatSeq);

            var tacticSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(560f, 560f), combatSeqOut);
            var tacticSelOut = GetDefaultOutputPort(tacticSelector);
            g.CreateSubgraphNode(new Vector2(120f, 740f), tacticSelOut, rangedPressure);
            g.CreateSubgraphNode(new Vector2(440f, 740f), tacticSelOut, closeQuarters);
            g.CreateSubgraphNode(new Vector2(760f, 740f), tacticSelOut, gapClose);
            g.CreateSubgraphNode(new Vector2(1080f, 740f), tacticSelOut, engageMelee);

            var combatRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(1240f, 560f), combatSeqOut);
            g.LinkField(combatRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // [2] Idle wait while waiting for encounter activation
            var idleWait = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(1280f, 200f), rootSelOut);
            g.SetNodeLocalFloat(idleWait, "Duration", 0.1f);

            return g.FinalizeGraph();
        }

        private static void AddFaceAndCombatMoveBranch(
            GraphContext g,
            object parentPort,
            float x,
            float y,
            CombatMoveId moveId,
            Type actionType,
            bool checkNotLastMove,
            Action<object> extraConditions)
        {
            var guard = g.CreateConditionalGuard(new Vector2(x, y), parentPort, "None", requiresAll: true);
            g.AddCondition(guard, typeof(HasBehaviourCapabilityCondition), c =>
            {
                g.LinkConditionField(c, "Self", AIBlackboardVariableNames.Self);
                g.SetConditionLocalEnum(c, "Move", moveId);
            });

            if (checkNotLastMove)
            {
                g.AddCondition(guard, typeof(NotLastExecutedMoveCondition), c =>
                {
                    g.LinkConditionField(c, "LastExecutedMove", AIBlackboardVariableNames.LastExecutedMove);
                    g.SetConditionLocalEnum(c, "DisallowedMove", moveId);
                });
            }

            extraConditions?.Invoke(guard);

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(x, y + 180f), GetDefaultOutputPort(guard));
            var seqOut = GetDefaultOutputPort(seq);

            var face = g.CreateAction(typeof(FacePlayerAction), new Vector2(x - 100f, y + 360f), seqOut);
            g.LinkField(face, "Self", AIBlackboardVariableNames.Self);

            var move = g.CreateAction(actionType, new Vector2(x + 120f, y + 360f), seqOut);
            g.LinkField(move, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(move, "LastExecutedMove", AIBlackboardVariableNames.LastExecutedMove);
        }

        private static GraphContext BeginGraph(
            string assetPath,
            string assetName,
            ScriptableObject sharedBlackboard,
            bool repeatStart,
            bool exposeSelf)
        {
            AssetDatabase.DeleteAsset(assetPath);

            var authoringType = FindRequiredType("Unity.Behavior.BehaviorAuthoringGraph");
            var graph = ScriptableObject.CreateInstance(authoringType);
            graph.name = assetName;
            AssetDatabase.CreateAsset(graph, assetPath);

            InvokeMethod(graph, "EnsureAuthoringDataIsUpToDate");

            // Attach shared blackboard to m_Blackboards.
            var blackboardsField = authoringType.GetField("m_Blackboards", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (blackboardsField?.GetValue(graph) is IList bbList && sharedBlackboard != null)
            {
                bbList.Add(sharedBlackboard);
            }

            var startNode = GetFirstRoot(graph, authoringType);
            if (startNode == null)
            {
                throw new InvalidOperationException($"Start node missing on {assetPath}");
            }

            startNode.GetType().GetField("Repeat", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.SetValue(startNode, repeatStart);

            // Configure Self exposure on the graph's embedded Blackboard.
            var selfOwnerId = typeof(BehaviorGraph).GetField("k_GraphSelfOwnerID", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
            var graphBlackboard = GetProperty(graph, "Blackboard");
            var varsByName = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var v in GetVariables(graphBlackboard))
            {
                var id = GetPropertyOrField(v, "ID");
                if (id != null && selfOwnerId != null && id.Equals(selfOwnerId))
                {
                    SetPropertyOrField(v, "IsExposed", exposeSelf);
                }

                var name = GetPropertyOrField(v, "Name") as string;
                if (!string.IsNullOrEmpty(name))
                {
                    varsByName[name] = v;
                }
            }

            foreach (var v in GetVariables(sharedBlackboard))
            {
                var name = GetPropertyOrField(v, "Name") as string;
                if (!string.IsNullOrEmpty(name))
                {
                    varsByName[name] = v;
                }
            }

            return new GraphContext(assetPath, authoringType, graph, startNode, varsByName);
        }

        private static void AddSharedVariable<T>(ScriptableObject blackboard, string name, T defaultValue)
        {
            var typedVarOpen = FindRequiredType("Unity.Behavior.GraphFramework.TypedVariableModel`1");
            var typedVarType = typedVarOpen.MakeGenericType(typeof(T));
            var variable = Activator.CreateInstance(typedVarType);

            SetPropertyOrField(variable, "ID", GenerateGuid());
            SetPropertyOrField(variable, "Name", name);
            SetPropertyOrField(variable, "IsExposed", true);
            SetPropertyOrField(variable, "IsShared", false);
            SetPropertyOrField(variable, "m_Value", defaultValue);

            var list = GetPropertyOrField(blackboard, "Variables") as IList
                ?? throw new InvalidOperationException("Blackboard.Variables is missing.");
            list.Add(variable);
        }

        private readonly struct BuiltGraph
        {
            public readonly string AssetPath;
            public readonly ScriptableObject Authoring;
            public readonly BehaviorGraph Runtime;

            public BuiltGraph(string assetPath, ScriptableObject authoring, BehaviorGraph runtime)
            {
                this.AssetPath = assetPath;
                this.Authoring = authoring;
                this.Runtime = runtime;
            }
        }

        private sealed class GraphContext
        {
            private readonly string assetPath;
            private readonly Type authoringType;
            private readonly ScriptableObject graph;
            private readonly object startNode;
            private readonly Dictionary<string, object> varsByName;
            private readonly MethodInfo createNodeMethod;
            private readonly MethodInfo getNodeInfoMethod;
            private readonly MethodInfo getCondInfoMethod;

            public object StartOutputPort => GetDefaultOutputPort(this.startNode);

            public GraphContext(
                string assetPath,
                Type authoringType,
                ScriptableObject graph,
                object startNode,
                Dictionary<string, object> varsByName)
            {
                this.assetPath = assetPath;
                this.authoringType = authoringType;
                this.graph = graph;
                this.startNode = startNode;
                this.varsByName = varsByName;
                this.createNodeMethod = FindCreateNode(authoringType);
                var registryType = FindRequiredType("Unity.Behavior.NodeRegistry");
                this.getNodeInfoMethod = registryType.GetMethod(
                    "GetInfo",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Type) },
                    null);
                var condUtilType = FindRequiredType("Unity.Behavior.ConditionUtility");
                this.getCondInfoMethod = condUtilType.GetMethod(
                    "GetInfoForConditionType",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Type) },
                    null);
            }

            public object CreateComposite(Type compositeRuntimeType, Vector2 position, object parentOutputPort)
            {
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { compositeRuntimeType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.CompositeNodeModel");
                return this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, parentOutputPort, new[] { info } });
            }

            public object CreateAction(Type actionRuntimeType, Vector2 position, object parentOutputPort)
            {
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { actionRuntimeType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.ActionNodeModel");
                return this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, parentOutputPort, new[] { info } });
            }

            public object CreateSetVariableBoolAction(Vector2 position, object parentOutputPort, string variableName, bool value)
            {
                var setVarType = FindRequiredType("Unity.Behavior.SetVariableValueAction");
                var node = this.CreateAction(setVarType, position, parentOutputPort);
                var targetVar = this.RequireVariable(variableName);

                var varField = GetOrCreateNodeField(node, "Variable", typeof(BlackboardVariable));
                SetPropertyOrField(varField, "LinkedVariable", targetVar);

                var valField = GetOrCreateNodeField(node, "Value", typeof(bool));
                SetPropertyOrField(valField, "LocalValue", new BlackboardVariable<bool> { Value = value });
                return node;
            }

            public object CreateStartOnEvent(Vector2 position, string channelVariableName)
            {
                var startOnEventType = FindRequiredType("Unity.Behavior.StartOnEvent");
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { startOnEventType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.StartOnEventModel");
                var node = this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, null, new[] { info } });

                var channelVar = this.RequireVariable(channelVariableName);
                var channelVarType = GetPropertyOrField(channelVar, "Type") as Type ?? typeof(CombatPhaseChangedEventChannel);
                var channelField = GetOrCreateNodeField(node, "ChannelVariable", channelVarType);
                SetPropertyOrField(channelField, "LinkedVariable", channelVar);
                return node;
            }

            public object CreateConditionalGuard(
                Vector2 position,
                object parentOutputPort,
                string observerTypeName,
                bool requiresAll)
            {
                var guardActionType = FindRequiredType("Unity.Behavior.ConditionalGuardAction");
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { guardActionType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.ConditionalGuardNodeModel");
                var guard = this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, parentOutputPort, new[] { info } });

                SetPropertyOrField(guard, "RequiresAllConditionsTrue", requiresAll);
                var observerEnumType = FindRequiredType("Unity.Behavior.ObserverAbortTarget");
                var observerVal = Enum.Parse(observerEnumType, observerTypeName);
                SetPropertyOrField(guard, "ObserverType", observerVal);
                return guard;
            }

            public void AddCondition(object guardNode, Type conditionRuntimeType, Action<object> configure)
            {
                var condInfo = this.getCondInfoMethod.Invoke(null, new object[] { conditionRuntimeType });
                var conditionInstance = Activator.CreateInstance(conditionRuntimeType);
                var condModelType = FindRequiredType("Unity.Behavior.ConditionModel");
                var condModel = Activator.CreateInstance(
                    condModelType,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { guardNode, conditionInstance, condInfo },
                    null);

                configure?.Invoke(condModel);

                if (GetPropertyOrField(guardNode, "ConditionModels") is IList list)
                {
                    list.Add(condModel);
                }
            }

            public object CreateSubgraphNode(Vector2 position, object parentOutputPort, BuiltGraph subgraph)
            {
                var runSubgraphType = FindRequiredType("Unity.Behavior.RunSubgraph");
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { runSubgraphType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.SubgraphNodeModel");
                var node = this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, parentOutputPort, new[] { info } });

                var subgraphField = GetOrCreateNodeField(node, "Subgraph", typeof(BehaviorGraph));

                var typedVarOpen = FindRequiredType("Unity.Behavior.GraphFramework.TypedVariableModel`1");
                var typedGraphVarType = typedVarOpen.MakeGenericType(typeof(BehaviorGraph));
                var inlineVar = Activator.CreateInstance(typedGraphVarType);
                SetPropertyOrField(inlineVar, "ID", GenerateGuid());
                SetPropertyOrField(inlineVar, "Name", "Subgraph");
                SetPropertyOrField(inlineVar, "m_Value", subgraph.Runtime);
                SetPropertyOrField(subgraphField, "LinkedVariable", inlineVar);

                var authoringField = node.GetType().GetField("m_SubgraphAuthoringAsset", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                authoringField?.SetValue(node, subgraph.Authoring);

                InvokeMethod(node, "EnsureFieldValuesAreUpToDate");

                // Explicitly bind every exposed variable on the subgraph (both embedded Blackboard
                // and linked shared blackboards such as AICombatBlackboard) to the parent graph's
                // matching variable so SubgraphNodeTransformer shares the exact same runtime
                // BlackboardVariable instances across the root graph and all subgraphs.
                this.LinkSubgraphExposedVariables(node, subgraph.Authoring);

                return node;
            }

            private void LinkSubgraphExposedVariables(object subgraphNode, ScriptableObject subgraphAuthoring)
            {
                if (subgraphAuthoring == null)
                {
                    return;
                }

                var subgraphBlackboard = GetProperty(subgraphAuthoring, "Blackboard");
                this.LinkSubgraphVariablesFromBlackboard(subgraphNode, subgraphBlackboard);

                var sharedBlackboardsField = this.authoringType.GetField(
                    "m_Blackboards",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (sharedBlackboardsField?.GetValue(subgraphAuthoring) is IEnumerable sharedBlackboards)
                {
                    foreach (var sharedBlackboard in sharedBlackboards)
                    {
                        this.LinkSubgraphVariablesFromBlackboard(subgraphNode, sharedBlackboard);
                    }
                }
            }

            private void LinkSubgraphVariablesFromBlackboard(object subgraphNode, object blackboard)
            {
                if (blackboard == null)
                {
                    return;
                }

                foreach (var subVar in GetVariables(blackboard))
                {
                    if (subVar == null)
                    {
                        continue;
                    }

                    var isExposed = GetPropertyOrField(subVar, "IsExposed") as bool? ?? false;
                    if (!isExposed)
                    {
                        continue;
                    }

                    var varName = GetPropertyOrField(subVar, "Name") as string;
                    if (string.IsNullOrEmpty(varName)
                        || varName == "Subgraph"
                        || varName == "Blackboard"
                        || !this.varsByName.TryGetValue(varName, out var parentVar))
                    {
                        continue;
                    }

                    var varType = GetPropertyOrField(subVar, "Type") as Type;
                    if (varType == null)
                    {
                        continue;
                    }

                    var field = GetOrCreateNodeField(subgraphNode, varName, varType);
                    SetPropertyOrField(field, "LinkedVariable", parentVar);

                    var varId = GetPropertyOrField(subVar, "ID");
                    if (varId != null)
                    {
                        InvokeMethod(subgraphNode, "SetVariableOverride", varId, true);
                    }
                }
            }

            public void LinkField(object node, string fieldName, string variableName)
            {
                var variable = this.RequireVariable(variableName);
                var varType = GetPropertyOrField(variable, "Type") as Type
                    ?? throw new InvalidOperationException($"Variable '{variableName}' has null Type.");
                var field = GetOrCreateNodeField(node, fieldName, varType);
                SetPropertyOrField(field, "LinkedVariable", variable);
            }

            public void SetNodeLocalFloat(object node, string fieldName, float value)
            {
                var field = GetOrCreateNodeField(node, fieldName, typeof(float));
                var localVal = GetPropertyOrField(field, "LocalValue") as BlackboardVariable;
                if (localVal != null)
                {
                    localVal.ObjectValue = value;
                }
            }

            public void LinkConditionField(object condModel, string fieldName, string variableName)
            {
                var variable = this.RequireVariable(variableName);
                var varType = GetPropertyOrField(variable, "Type") as Type
                    ?? throw new InvalidOperationException($"Variable '{variableName}' has null Type.");
                var field = GetOrCreateConditionField(condModel, fieldName, varType);
                SetPropertyOrField(field, "LinkedVariable", variable);
            }

            public void SetConditionLocalFloat(object condModel, string fieldName, float value)
            {
                var field = GetOrCreateConditionField(condModel, fieldName, typeof(float));
                var localVal = GetPropertyOrField(field, "LocalValue") as BlackboardVariable;
                if (localVal != null)
                {
                    localVal.ObjectValue = value;
                }
            }

            public void SetConditionLocalEnum<TEnum>(object condModel, string fieldName, TEnum value) where TEnum : Enum
            {
                var field = GetOrCreateConditionField(condModel, fieldName, typeof(TEnum));
                var localVal = GetPropertyOrField(field, "LocalValue") as BlackboardVariable;
                if (localVal != null)
                {
                    localVal.ObjectValue = value;
                }
            }

            public void LinkConditionVariableComparisonBool(
                object condModel,
                string variableName,
                ConditionOperator op,
                bool comparisonValue)
            {
                var variable = this.RequireVariable(variableName);
                var varField = GetOrCreateConditionField(condModel, "Variable", typeof(BlackboardVariable));
                SetPropertyOrField(varField, "LinkedVariable", variable);

                var opField = GetOrCreateConditionField(condModel, "Operator", typeof(ConditionOperator));
                var opLocal = GetPropertyOrField(opField, "LocalValue") as BlackboardVariable;
                if (opLocal != null)
                {
                    opLocal.ObjectValue = op;
                }

                var cmpField = GetOrCreateConditionField(condModel, "ComparisonValue", typeof(BlackboardVariable));
                SetPropertyOrField(cmpField, "LocalValue", new BlackboardVariable<bool> { Value = comparisonValue });
            }

            public BuiltGraph FinalizeGraph()
            {
                if (GetPropertyOrField(this.graph, "Nodes") is IEnumerable nodes)
                {
                    foreach (var node in nodes)
                    {
                        if (node != null)
                        {
                            InvokeMethod(node, "OnValidate");
                        }
                    }
                }

                InvokeMethod(this.graph, "SetAssetDirty", true);

                var buildMethod = this.authoringType.GetMethod(
                    "BuildRuntimeGraph",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var runtimeObj = buildMethod?.Invoke(this.graph, new object[] { true });

                EditorUtility.SetDirty(this.graph);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(this.assetPath);

                var runtimeGraph = runtimeObj as BehaviorGraph
                    ?? AssetDatabase.LoadAllAssetsAtPath(this.assetPath).OfType<BehaviorGraph>().FirstOrDefault();

                if (runtimeGraph == null)
                {
                    throw new InvalidOperationException($"Runtime BehaviorGraph missing after building {this.assetPath}");
                }

                var rootGraph = GetPropertyOrField(runtimeGraph, "RootGraph");
                var rootNode = rootGraph != null ? GetPropertyOrField(rootGraph, "Root") : null;
                if (rootGraph == null || rootNode == null)
                {
                    throw new InvalidOperationException($"Compiled graph has null Root on {this.assetPath}");
                }

                var hasPlaceholder = GetPropertyOrField(runtimeGraph, "CompiledWithPlaceholderNode") as bool? ?? false;
                if (hasPlaceholder)
                {
                    throw new InvalidOperationException($"Compiled graph contains placeholder nodes on {this.assetPath}");
                }

                return new BuiltGraph(this.assetPath, this.graph, runtimeGraph);
            }

            private object RequireVariable(string name)
            {
                if (!this.varsByName.TryGetValue(name, out var variable))
                {
                    throw new InvalidOperationException($"Variable '{name}' not found on graph '{this.assetPath}'.");
                }

                return variable;
            }
        }

        private static object GenerateGuid()
        {
            var guidType = FindRequiredType("Unity.Behavior.GraphFramework.SerializableGUID");
            var gen = guidType.GetMethod("Generate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return gen.Invoke(null, null);
        }

        private static IEnumerable<object> GetVariables(object blackboard)
        {
            if (blackboard == null)
            {
                yield break;
            }

            if (GetPropertyOrField(blackboard, "Variables") is IEnumerable vars)
            {
                foreach (var v in vars)
                {
                    if (v != null)
                    {
                        yield return v;
                    }
                }
            }
        }

        private static object GetOrCreateNodeField(object node, string fieldName, Type fieldType)
        {
            var method = node.GetType().GetMethod("GetOrCreateField", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return method?.Invoke(node, new object[] { fieldName, fieldType })
                ?? throw new InvalidOperationException($"GetOrCreateField failed for {fieldName} on {node.GetType().Name}");
        }

        private static object GetOrCreateConditionField(object condModel, string fieldName, Type fieldType)
        {
            var method = condModel.GetType().GetMethod("GetOrCreateField", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return method?.Invoke(condModel, new object[] { fieldName, fieldType })
                ?? throw new InvalidOperationException($"GetOrCreateField failed for {fieldName} on ConditionModel");
        }

        private static void EnsureDirectory(string assetDir)
        {
            if (!Directory.Exists(assetDir))
            {
                Directory.CreateDirectory(assetDir);
            }
        }

        private static object GetFirstRoot(object graph, Type authoringType)
        {
            var rootsProp = authoringType.GetProperty("Roots", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (rootsProp?.GetValue(graph) is IEnumerable roots)
            {
                foreach (var root in roots)
                {
                    return root;
                }
            }

            return null;
        }

        private static object GetDefaultOutputPort(object node)
        {
            var method = node.GetType().GetMethod("TryDefaultOutputPortModel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (method != null)
            {
                var args = new object[] { null };
                var ok = (bool)method.Invoke(node, args);
                if (ok)
                {
                    return args[0];
                }
            }

            var prop = node.GetType().GetProperty("OutputPortModels", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop?.GetValue(node) is IEnumerable ports)
            {
                foreach (var port in ports)
                {
                    return port;
                }
            }

            return null;
        }

        private static MethodInfo FindCreateNode(Type authoringType)
        {
            for (var t = authoringType; t != null; t = t.BaseType)
            {
                var m = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(x =>
                        x.Name == "CreateNode"
                        && x.GetParameters().Length == 4
                        && x.GetParameters()[0].ParameterType == typeof(Type));
                if (m != null)
                {
                    return m;
                }
            }

            return null;
        }

        private static Type ResolveModelType(object nodeInfo)
        {
            var prop = nodeInfo.GetType().GetProperty("ModelType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var val = prop?.GetValue(nodeInfo)
                ?? nodeInfo.GetType().GetField("ModelType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(nodeInfo);
            if (val is Type t)
            {
                return t;
            }

            return val?.GetType().GetProperty("Type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(val) as Type;
        }

        private static object InvokeMethod(object target, string methodName, params object[] args)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                var exact = methods.FirstOrDefault(m => m.Name == methodName && m.GetParameters().Length == args.Length);
                if (exact != null)
                {
                    return exact.Invoke(target, args);
                }

                var zeroArg = methods.FirstOrDefault(m => m.Name == methodName && m.GetParameters().Length == 0);
                if (zeroArg != null && args.Length > 0)
                {
                    return zeroArg.Invoke(target, null);
                }

                var withDefaults = methods.FirstOrDefault(m =>
                    m.Name == methodName
                    && m.GetParameters().All(p => p.HasDefaultValue)
                    && args.Length == 0);
                if (withDefaults != null)
                {
                    var defaults = withDefaults.GetParameters().Select(p => p.DefaultValue).ToArray();
                    return withDefaults.Invoke(target, defaults);
                }
            }

            return null;
        }

        private static object GetProperty(object target, string propName)
        {
            return GetPropertyOrField(target, propName);
        }

        private static object GetPropertyOrField(object target, string memberName)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var p = t.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null)
                {
                    return p.GetValue(target);
                }

                var f = t.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    return f.GetValue(target);
                }
            }

            return null;
        }

        private static void SetPropertyOrField(object target, string memberName, object value)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var p = t.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.CanWrite)
                {
                    p.SetValue(target, value);
                    return;
                }

                var f = t.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    f.SetValue(target, value);
                    return;
                }
            }
        }

        private static Type FindRequiredType(string fullName)
        {
            foreach (var assembly in UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies())
            {
                try
                {
                    var t = assembly.GetType(fullName);
                    if (t != null)
                    {
                        return t;
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                }
            }

            throw new InvalidOperationException($"Required type '{fullName}' could not be found in loaded assemblies.");
        }
    }
}
#endif
