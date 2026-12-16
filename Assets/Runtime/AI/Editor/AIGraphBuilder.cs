#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using Unity.Behavior;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AI
{
    /// <summary>
    /// Programmatically authors and compiles the 8-layer modular AI Behavior Graph taxonomy:
    /// shared Blackboard, Tactic subgraphs, Archetype subgraphs, co-located Entity Brains,
    /// and the universal <c>EntityShellGraph</c> root.
    /// </summary>
    public static class AIGraphBuilder
    {
        public const string GraphsDirectory = "Assets/Runtime/AI/Graphs";
        public const string TacticsDirectory = "Assets/Runtime/AI/Graphs/Tactics";
        public const string ArchetypesDirectory = "Assets/Runtime/AI/Graphs/Archetypes";

        public const string EventChannelAssetPath = "Assets/Runtime/AI/Graphs/CombatPhaseChangedEventChannel.asset";
        public const string SharedBlackboardAssetPath = "Assets/Runtime/AI/Graphs/AICombatBlackboard.asset";
        public const string EntityShellGraphPath = "Assets/Runtime/AI/Graphs/EntityShellGraph.asset";

        // Tactic subgraph asset paths
        public const string CloseToMeleeTacticPath = "Assets/Runtime/AI/Graphs/Tactics/CloseToMeleeTactic.asset";
        public const string PunishPocketTacticPath = "Assets/Runtime/AI/Graphs/Tactics/PunishPocketTactic.asset";
        public const string CloseGapTacticPath = "Assets/Runtime/AI/Graphs/Tactics/CloseGapTactic.asset";
        public const string RangedPressureTacticPath = "Assets/Runtime/AI/Graphs/Tactics/RangedPressureTactic.asset";
        public const string MaintainDistanceTacticPath = "Assets/Runtime/AI/Graphs/Tactics/MaintainDistanceTactic.asset";
        public const string HoldPerimeterTacticPath = "Assets/Runtime/AI/Graphs/Tactics/HoldPerimeterTactic.asset";
        public const string SupportAlliesTacticPath = "Assets/Runtime/AI/Graphs/Tactics/SupportAlliesTactic.asset";
        public const string KamikazeTacticPath = "Assets/Runtime/AI/Graphs/Tactics/KamikazeTactic.asset";
        public const string UnstuckTacticPath = "Assets/Runtime/AI/Graphs/Tactics/UnstuckTactic.asset";

        // Archetype subgraph asset paths
        public const string AggressiveArchetypePath = "Assets/Runtime/AI/Graphs/Archetypes/AggressiveArchetype.asset";
        public const string DefensiveArchetypePath = "Assets/Runtime/AI/Graphs/Archetypes/DefensiveArchetype.asset";
        public const string SupportiveArchetypePath = "Assets/Runtime/AI/Graphs/Archetypes/SupportiveArchetype.asset";
        public const string BalancedArchetypePath = "Assets/Runtime/AI/Graphs/Archetypes/BalancedArchetype.asset";
        public const string RangedChaffArchetypePath = "Assets/Runtime/AI/Graphs/Archetypes/RangedChaffArchetype.asset";

        // Co-located Entity Brain asset paths
        public const string EliteBrainPath = "Assets/Runtime/Elite/EliteBrain.asset";
        public const string BossBrainPath = "Assets/Runtime/Boss/BossBrain.asset";

        private static readonly string[] ObsoleteGraphPaths =
        {
            "Assets/Runtime/AI/Graphs/EngageMeleeSubgraph.asset",
            "Assets/Runtime/AI/Graphs/CloseQuartersPunishSubgraph.asset",
            "Assets/Runtime/AI/Graphs/GapCloseTacticsSubgraph.asset",
            "Assets/Runtime/AI/Graphs/RangedPressureSubgraph.asset",
            "Assets/Runtime/Enemy/PatrolSlashEnemyGraph.asset",
            "Assets/Runtime/Elite/EliteCombatGraph.asset",
            "Assets/Runtime/Boss/BossCombat.asset",
        };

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

        public static void BuildRangedChaffFromBatch()
        {
            var sharedBlackboard = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SharedBlackboardAssetPath);
            if (sharedBlackboard == null)
            {
                throw new InvalidOperationException($"Missing shared blackboard at {SharedBlackboardAssetPath}.");
            }

            var rangedChaff = BuildRangedChaffArchetype(sharedBlackboard);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AIGraphBuilder] Built {rangedChaff.Runtime.name} at {RangedChaffArchetypePath}.");
        }

        public static string BuildAll()
        {
            EnsureDirectory(GraphsDirectory);
            EnsureDirectory(TacticsDirectory);
            EnsureDirectory(ArchetypesDirectory);
            EnsureDirectory("Assets/Runtime/Enemy");
            EnsureDirectory("Assets/Runtime/Elite");
            EnsureDirectory("Assets/Runtime/Boss");

            DeleteObsoleteGraphs();

            var eventChannel = EnsureEventChannelAsset();
            var sharedBlackboard = BuildSharedBlackboard(eventChannel);

            // Layer 6: Tactic subgraphs (explicit direct-GetComponent verb actions & Blackboard verb slots)
            var closeToMelee = BuildCloseToMeleeTactic(sharedBlackboard);
            var punishPocket = BuildPunishPocketTactic(sharedBlackboard);
            var closeGap = BuildCloseGapTactic(sharedBlackboard);
            var rangedPressure = BuildRangedPressureTactic(sharedBlackboard);
            var maintainDistance = BuildMaintainDistanceTactic(sharedBlackboard);
            var holdPerimeter = BuildHoldPerimeterTactic(sharedBlackboard);
            var supportAllies = BuildSupportAlliesTactic(sharedBlackboard);
            var kamikaze = BuildKamikazeTactic(sharedBlackboard);
            var unstuck = BuildUnstuckTactic(sharedBlackboard);

            // Layer 4: Archetype subgraphs (Situation -> Tactic)
            var aggressive = BuildAggressiveArchetype(sharedBlackboard, punishPocket, closeGap, closeToMelee, holdPerimeter);
            var defensive = BuildDefensiveArchetype(sharedBlackboard, maintainDistance, rangedPressure, closeToMelee);
            var supportive = BuildSupportiveArchetype(sharedBlackboard, maintainDistance, supportAllies, rangedPressure);
            var balanced = BuildBalancedArchetype(sharedBlackboard, maintainDistance, rangedPressure, punishPocket, closeGap, closeToMelee, holdPerimeter);
            var rangedChaff = BuildRangedChaffArchetype(sharedBlackboard);

            // Layer 2: Co-located Entity Brains
            var eliteBrain = BuildEliteBrain(sharedBlackboard, closeGap, punishPocket, aggressive);
            var bossBrain = BuildBossBrain(sharedBlackboard, rangedPressure, aggressive);

            // Layer 1: Universal Root Shell
            var shell = BuildEntityShellGraph(sharedBlackboard, unstuck);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Rebuild deletes and recreates graph sub-assets, so prefab fileIDs and
            // blackboard override GUIDs from the previous build no longer resolve.
            AIPrefabWirer.RelinkBehaviorGraphs();

            return
                $"Built AICombatBlackboard + 9 Tactics + 5 Archetypes + 2 Entity Brains + EntityShellGraph: " +
                $"Shell={shell.Runtime.name}, " +
                $"Brains=[{eliteBrain.Runtime.name}, {bossBrain.Runtime.name}], " +
                $"Archetypes=[{aggressive.Runtime.name}, {defensive.Runtime.name}, {supportive.Runtime.name}, {balanced.Runtime.name}, {rangedChaff.Runtime.name}]";
        }

        private static void DeleteObsoleteGraphs()
        {
            for (var i = 0; i < ObsoleteGraphPaths.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ObsoleteGraphPaths[i]) != null)
                {
                    AssetDatabase.DeleteAsset(ObsoleteGraphPaths[i]);
                }
            }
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

            // Target & spatial sensors
            AddSharedVariable<GameObject>(blackboard, AIBlackboardVariableNames.PlayerTarget, null);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.HasPlayerTarget, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.DistanceToPlayer, 999f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.VerticalOffsetToPlayer, 0f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.IsPlayerElevated, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.IsStuck, false);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.StuckEscape, StuckEscape.None);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.DistanceToFacingWall, 999f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.PlayerCornerednessRatio, 0f);

            // Health & phase sensors
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CurrentHealthRatio, 1f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CurrentCombatPhase, CombatPhase.PhaseOne);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.CombatPhaseChanged, defaultEventChannel);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.PendingPhaseTransition, false);

            // Execution memory
            AddSharedVariable<AIVerbBase>(blackboard, AIBlackboardVariableNames.LastExecutedVerb, null);

            // Instance configuration & polymorphic verb slots
            AddSharedVariable<BehaviorGraph>(blackboard, AIBlackboardVariableNames.BrainGraph, null);
            AddSharedVariable<AIVerbBase>(blackboard, AIBlackboardVariableNames.PhaseTransitionVerb, null);
            AddSharedVariable<AIVerbBase>(blackboard, AIBlackboardVariableNames.IdleVerb, null);
            AddSharedVariable<AIVerbBase>(blackboard, AIBlackboardVariableNames.SupportVerb, null);
            AddSharedVariable<AIVerbBase>(blackboard, AIBlackboardVariableNames.DetonateVerb, null);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.AggroDetectionRange, 12f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.MeleeAttackRange, 3f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LongAttackRange, 9f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LowHealthThreshold, 0.25f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.RecoveryRestDuration, 0.2f);

            // Squad state
            AddSharedVariable(blackboard, AIBlackboardVariableNames.HasAttackToken, true);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.AssignedSlotOffset, 0f);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LivingAllyCount, 0);
            AddSharedVariable(blackboard, AIBlackboardVariableNames.LowestAllyHealthRatio, 1f);
            AddSharedVariable<GameObject>(blackboard, AIBlackboardVariableNames.SupportTarget, null);

            InvokeMethod(blackboard, "SetAssetDirty", true);
            InvokeMethod(blackboard, "RebuildAndSave");
            EditorUtility.SetDirty(blackboard);
            AssetDatabase.SaveAssets();
            return blackboard;
        }

        // =====================================================================
        // Layer 6: Tactic Subgraphs (Goal-oriented "Do X", no macro range guard)
        // =====================================================================

        private static BuiltGraph BuildCloseToMeleeTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                CloseToMeleeTacticPath,
                "CloseToMeleeTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes CloseToMelee tactic");

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var seqOut = GetDefaultOutputPort(seq);

            var chase = g.CreateAction(typeof(ChasePlayerAction), new Vector2(120f, 200f), seqOut);
            g.LinkField(chase, "Self", AIBlackboardVariableNames.Self);
            g.LinkField(chase, "StopDistance", AIBlackboardVariableNames.MeleeAttackRange);
            g.LinkField(chase, "MaxChaseDistance", AIBlackboardVariableNames.AggroDetectionRange);
            g.LinkField(chase, "TargetOffsetX", AIBlackboardVariableNames.AssignedSlotOffset);
            g.SetNodeLocalFloat(chase, "StandoffDistance", 0f);

            var meleeGuard = g.CreateConditionalGuard(new Vector2(520f, 200f), seqOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, meleeGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.MeleeAttackRange);

            var attackSelector = g.CreateComposite(
                FindRequiredType("Unity.Behavior.SelectorComposite"),
                new Vector2(520f, 380f),
                GetDefaultOutputPort(meleeGuard));
            var attackOut = GetDefaultOutputPort(attackSelector);

            // Prefer FlankStrike when the entity has it; MeleeSlash remains the fallback.
            g.CreateTypedVerbAction(
                typeof(ExecuteFlankStrikeAction),
                new Vector2(400f, 560f),
                attackOut,
                avoidRepeat: false,
                recordAsLastVerb: true);
            g.CreateTypedVerbAction(
                typeof(ExecuteMeleeSlashAction),
                new Vector2(640f, 560f),
                attackOut,
                avoidRepeat: false,
                recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildPunishPocketTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                PunishPocketTacticPath,
                "PunishPocketTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes PunishPocket tactic");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] GroundSlam (avoid repeat)
            g.CreateTypedVerbAction(typeof(ExecuteGroundSlamAction), new Vector2(0f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            // [1] Warp escape (DistanceToFacingWall <= 3.5, avoid repeat)
            var warpGuard = g.CreateConditionalGuard(new Vector2(340f, 200f), selOut, "None", requiresAll: true);
            g.AddCondition(warpGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToFacingWall);
                g.SetConditionLocalFloat(c, "MinDistance", 0f);
                g.SetConditionLocalFloat(c, "MaxDistance", 3.5f);
            });
            g.CreateTypedVerbAction(typeof(ExecuteWarpAction), new Vector2(340f, 380f), GetDefaultOutputPort(warpGuard), avoidRepeat: true, recordAsLastVerb: true);

            // [2] MeleeSlash (avoid repeat)
            g.CreateTypedVerbAction(typeof(ExecuteMeleeSlashAction), new Vector2(680f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            // [3] MeleeSlash repeat fallback
            g.CreateTypedVerbAction(typeof(ExecuteMeleeSlashAction), new Vector2(1020f, 200f), selOut, avoidRepeat: false, recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildCloseGapTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                CloseGapTacticPath,
                "CloseGapTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes CloseGap tactic");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] Elevated player -> LeapSlam
            var elevatedGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddBoolCondition(g, elevatedGuard, AIBlackboardVariableNames.IsPlayerElevated, true);
            g.CreateTypedVerbAction(typeof(ExecuteLeapSlamAction), new Vector2(0f, 380f), GetDefaultOutputPort(elevatedGuard), avoidRepeat: true, recordAsLastVerb: true);

            // [1] Open runway -> ChargeAttack
            var runwayGuard = g.CreateConditionalGuard(new Vector2(340f, 200f), selOut, "None", requiresAll: true);
            g.AddCondition(runwayGuard, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", AIBlackboardVariableNames.DistanceToFacingWall);
                g.SetConditionLocalFloat(c, "MinDistance", 3.0f);
                g.SetConditionLocalFloat(c, "MaxDistance", 999f);
            });
            g.CreateTypedVerbAction(typeof(ExecuteChargeAttackAction), new Vector2(340f, 380f), GetDefaultOutputPort(runwayGuard), avoidRepeat: true, recordAsLastVerb: true);

            // [2] LeapSlam (avoid repeat)
            g.CreateTypedVerbAction(typeof(ExecuteLeapSlamAction), new Vector2(680f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            // [3] Warp (avoid repeat)
            g.CreateTypedVerbAction(typeof(ExecuteWarpAction), new Vector2(1020f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildRangedPressureTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                RangedPressureTacticPath,
                "RangedPressureTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes RangedPressure tactic");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            g.CreateTypedVerbAction(typeof(ExecuteBeamAttackAction), new Vector2(0f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteSlamBarrageAction), new Vector2(340f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteWarpAction), new Vector2(680f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteLeapSlamAction), new Vector2(1020f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildMaintainDistanceTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                MaintainDistanceTacticPath,
                "MaintainDistanceTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes MaintainDistance tactic");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            g.CreateTypedVerbAction(typeof(ExecuteWarpAction), new Vector2(120f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteBeamAttackAction), new Vector2(480f, 200f), selOut, avoidRepeat: true, recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildHoldPerimeterTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                HoldPerimeterTacticPath,
                "HoldPerimeterTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes HoldPerimeter tactic");

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var seqOut = GetDefaultOutputPort(seq);

            var chase = g.CreateAction(typeof(ChasePlayerAction), new Vector2(120f, 200f), seqOut);
            g.LinkField(chase, "Self", AIBlackboardVariableNames.Self);
            g.SetNodeLocalFloat(chase, "StopDistance", 0.6f);
            g.LinkField(chase, "MaxChaseDistance", AIBlackboardVariableNames.AggroDetectionRange);
            g.LinkField(chase, "TargetOffsetX", AIBlackboardVariableNames.AssignedSlotOffset);
            g.SetNodeLocalFloat(chase, "StandoffDistance", 4.0f);

            var face = g.CreateAction(typeof(FacePlayerAction), new Vector2(480f, 200f), seqOut);
            g.LinkField(face, "Self", AIBlackboardVariableNames.Self);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildSupportAlliesTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                SupportAlliesTacticPath,
                "SupportAlliesTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes SupportAllies tactic");

            g.CreateExecuteVerbFromVariableAction(
                new Vector2(280f, 200f),
                g.StartOutputPort,
                AIBlackboardVariableNames.SupportVerb,
                avoidRepeat: false,
                recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildKamikazeTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                KamikazeTacticPath,
                "KamikazeTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes Kamikaze tactic");

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var seqOut = GetDefaultOutputPort(seq);

            var chase = g.CreateAction(typeof(ChasePlayerAction), new Vector2(100f, 200f), seqOut);
            g.LinkField(chase, "Self", AIBlackboardVariableNames.Self);
            g.SetNodeLocalFloat(chase, "StopDistance", 1.0f);
            g.LinkField(chase, "MaxChaseDistance", AIBlackboardVariableNames.AggroDetectionRange);
            g.SetNodeLocalFloat(chase, "TargetOffsetX", 0f);
            g.SetNodeLocalFloat(chase, "StandoffDistance", 0f);

            var burstSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(520f, 200f), seqOut);
            var burstOut = GetDefaultOutputPort(burstSelector);
            g.CreateExecuteVerbFromVariableAction(new Vector2(260f, 400f), burstOut, AIBlackboardVariableNames.DetonateVerb, avoidRepeat: false, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteGroundSlamAction), new Vector2(560f, 400f), burstOut, avoidRepeat: false, recordAsLastVerb: true);
            g.CreateTypedVerbAction(typeof(ExecuteLeapSlamAction), new Vector2(860f, 400f), burstOut, avoidRepeat: false, recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        // =====================================================================
        // Layer 4: Archetype Subgraphs (Situation -> Tactic Directives)
        // =====================================================================

        private static BuiltGraph BuildAggressiveArchetype(
            ScriptableObject sharedBlackboard,
            BuiltGraph punishPocket,
            BuiltGraph closeGap,
            BuiltGraph closeToMelee,
            BuiltGraph holdPerimeter)
        {
            var g = BeginGraph(
                AggressiveArchetypePath,
                "AggressiveArchetype",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] adopts Aggressive archetype");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] PlayerInPocket & HasAttackToken -> PunishPocketTactic
            var pocketGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, pocketGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.MeleeAttackRange);
            AddBoolCondition(g, pocketGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(0f, 400f), GetDefaultOutputPort(pocketGuard), punishPocket);

            // [1] PlayerInMidRange & HasAttackToken -> CloseGapTactic
            var midGuard = g.CreateConditionalGuard(new Vector2(360f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, midGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.MeleeAttackRange, AIBlackboardVariableNames.LongAttackRange);
            AddBoolCondition(g, midGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(360f, 400f), GetDefaultOutputPort(midGuard), closeGap);

            // [2] HasAttackToken -> CloseToMeleeTactic
            var tokenGuard = g.CreateConditionalGuard(new Vector2(720f, 200f), selOut, "None", requiresAll: true);
            AddBoolCondition(g, tokenGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(720f, 400f), GetDefaultOutputPort(tokenGuard), closeToMelee);

            // [3] Fallback -> HoldPerimeterTactic
            g.CreateStaticSubgraphNode(new Vector2(1080f, 200f), selOut, holdPerimeter);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildDefensiveArchetype(
            ScriptableObject sharedBlackboard,
            BuiltGraph maintainDistance,
            BuiltGraph rangedPressure,
            BuiltGraph closeToMelee)
        {
            var g = BeginGraph(
                DefensiveArchetypePath,
                "DefensiveArchetype",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] adopts Defensive archetype");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] PlayerInPocket -> MaintainDistanceTactic
            var pocketGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, pocketGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.MeleeAttackRange);
            g.CreateStaticSubgraphNode(new Vector2(0f, 400f), GetDefaultOutputPort(pocketGuard), maintainDistance);

            // [1] PlayerInFarRange -> RangedPressureTactic
            var farGuard = g.CreateConditionalGuard(new Vector2(360f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, farGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.LongAttackRange, 999f);
            g.CreateStaticSubgraphNode(new Vector2(360f, 400f), GetDefaultOutputPort(farGuard), rangedPressure);

            // [2] Fallback -> MaintainDistanceTactic -> CloseToMeleeTactic
            g.CreateStaticSubgraphNode(new Vector2(720f, 200f), selOut, maintainDistance);
            g.CreateStaticSubgraphNode(new Vector2(1080f, 200f), selOut, closeToMelee);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildSupportiveArchetype(
            ScriptableObject sharedBlackboard,
            BuiltGraph maintainDistance,
            BuiltGraph supportAllies,
            BuiltGraph rangedPressure)
        {
            var g = BeginGraph(
                SupportiveArchetypePath,
                "SupportiveArchetype",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] adopts Supportive archetype");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] PlayerInPocket -> MaintainDistanceTactic
            var pocketGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, pocketGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.MeleeAttackRange);
            g.CreateStaticSubgraphNode(new Vector2(0f, 400f), GetDefaultOutputPort(pocketGuard), maintainDistance);

            // [1] LowestAllyHealthRatio <= 0.6 -> SupportAlliesTactic
            var allyGuard = g.CreateConditionalGuard(new Vector2(360f, 200f), selOut, "None", requiresAll: true);
            g.AddCondition(allyGuard, typeof(FloatAtMostCondition), c =>
            {
                g.LinkConditionField(c, "Value", AIBlackboardVariableNames.LowestAllyHealthRatio);
                g.SetConditionLocalFloat(c, "Threshold", 0.6f);
            });
            g.CreateStaticSubgraphNode(new Vector2(360f, 400f), GetDefaultOutputPort(allyGuard), supportAllies);

            // [2] Fallback -> RangedPressureTactic -> MaintainDistanceTactic
            g.CreateStaticSubgraphNode(new Vector2(720f, 200f), selOut, rangedPressure);
            g.CreateStaticSubgraphNode(new Vector2(1080f, 200f), selOut, maintainDistance);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildBalancedArchetype(
            ScriptableObject sharedBlackboard,
            BuiltGraph maintainDistance,
            BuiltGraph rangedPressure,
            BuiltGraph punishPocket,
            BuiltGraph closeGap,
            BuiltGraph closeToMelee,
            BuiltGraph holdPerimeter)
        {
            var g = BeginGraph(
                BalancedArchetypePath,
                "BalancedArchetype",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] adopts Balanced archetype");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] SelfLowHealth -> MaintainDistanceTactic
            var lowHpGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddSelfLowHealthCondition(g, lowHpGuard);
            g.CreateStaticSubgraphNode(new Vector2(0f, 400f), GetDefaultOutputPort(lowHpGuard), maintainDistance);

            // [1] PlayerInFarRange -> RangedPressureTactic
            var farGuard = g.CreateConditionalGuard(new Vector2(320f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, farGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.LongAttackRange, 999f);
            g.CreateStaticSubgraphNode(new Vector2(320f, 400f), GetDefaultOutputPort(farGuard), rangedPressure);

            // [2] PlayerInPocket & HasAttackToken -> PunishPocketTactic
            var pocketGuard = g.CreateConditionalGuard(new Vector2(640f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, pocketGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.MeleeAttackRange);
            AddBoolCondition(g, pocketGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(640f, 400f), GetDefaultOutputPort(pocketGuard), punishPocket);

            // [3] PlayerInMidRange & HasAttackToken -> CloseGapTactic
            var midGuard = g.CreateConditionalGuard(new Vector2(960f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, midGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.MeleeAttackRange, AIBlackboardVariableNames.LongAttackRange);
            AddBoolCondition(g, midGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(960f, 400f), GetDefaultOutputPort(midGuard), closeGap);

            // [4] HasAttackToken -> CloseToMeleeTactic
            var tokenGuard = g.CreateConditionalGuard(new Vector2(1280f, 200f), selOut, "None", requiresAll: true);
            AddBoolCondition(g, tokenGuard, AIBlackboardVariableNames.HasAttackToken, true);
            g.CreateStaticSubgraphNode(new Vector2(1280f, 400f), GetDefaultOutputPort(tokenGuard), closeToMelee);

            // [5] Fallback -> HoldPerimeterTactic
            g.CreateStaticSubgraphNode(new Vector2(1600f, 200f), selOut, holdPerimeter);

            return g.FinalizeGraph();
        }

        /// <summary>
        /// Horde archer. Walks to a 12m standoff (closing or backing away), then fires.
        /// Not the elite ranged-pressure tactic: that one beams, warps, and slams.
        /// </summary>
        private static BuiltGraph BuildRangedChaffArchetype(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                RangedChaffArchetypePath,
                "RangedChaffArchetype",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] adopts RangedChaff archetype");

            var seq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var seqOut = GetDefaultOutputPort(seq);

            var chase = g.CreateAction(typeof(ChasePlayerAction), new Vector2(80f, 200f), seqOut);
            g.LinkField(chase, "Self", AIBlackboardVariableNames.Self);
            g.SetNodeLocalFloat(chase, "StopDistance", 0.75f);
            g.LinkField(chase, "MaxChaseDistance", AIBlackboardVariableNames.AggroDetectionRange);
            g.SetNodeLocalFloat(chase, "TargetOffsetX", 0f);
            g.SetNodeLocalFloat(chase, "StandoffDistance", 12f);

            var face = g.CreateAction(typeof(FacePlayerAction), new Vector2(420f, 200f), seqOut);
            g.LinkField(face, "Self", AIBlackboardVariableNames.Self);

            g.CreateTypedVerbAction(
                typeof(ExecuteRangedShotAction),
                new Vector2(760f, 200f),
                seqOut,
                avoidRepeat: false,
                recordAsLastVerb: true);

            return g.FinalizeGraph();
        }

        // =====================================================================
        // Layer 2: Co-located Entity Brains
        // =====================================================================

        private static BuiltGraph BuildEliteBrain(
            ScriptableObject sharedBlackboard,
            BuiltGraph closeGap,
            BuiltGraph punishPocket,
            BuiltGraph aggressiveArchetype)
        {
            var g = BeginGraph(
                EliteBrainPath,
                "EliteBrain",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] runs Elite brain");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] Reactive low-health pressure branch: SelfLowHealth -> CloseGap / PunishPocket
            var lowHpGuard = g.CreateConditionalGuard(new Vector2(80f, 200f), selOut, "None", requiresAll: true);
            AddSelfLowHealthCondition(g, lowHpGuard);

            var pressureSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(80f, 380f), GetDefaultOutputPort(lowHpGuard));
            var pressureOut = GetDefaultOutputPort(pressureSelector);
            g.CreateStaticSubgraphNode(new Vector2(-80f, 560f), pressureOut, closeGap);
            g.CreateStaticSubgraphNode(new Vector2(240f, 560f), pressureOut, punishPocket);

            // [1] Fall through to AggressiveArchetype
            g.CreateStaticSubgraphNode(new Vector2(560f, 200f), selOut, aggressiveArchetype);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildBossBrain(
            ScriptableObject sharedBlackboard,
            BuiltGraph rangedPressure,
            BuiltGraph aggressiveArchetype)
        {
            var g = BeginGraph(
                BossBrainPath,
                "BossBrain",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] runs Boss brain");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            // [0] PhaseThree & PlayerInMidRange -> RangedPressureTactic
            var phaseThreeMidGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            g.AddCondition(phaseThreeMidGuard, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonEnum(c, AIBlackboardVariableNames.CurrentCombatPhase, ConditionOperator.Equal, CombatPhase.PhaseThree);
            });
            AddDistanceRangeCondition(g, phaseThreeMidGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.MeleeAttackRange, AIBlackboardVariableNames.LongAttackRange);
            g.CreateStaticSubgraphNode(new Vector2(0f, 400f), GetDefaultOutputPort(phaseThreeMidGuard), rangedPressure);

            // [1] PlayerInFarRange -> RangedPressureTactic
            var farGuard = g.CreateConditionalGuard(new Vector2(400f, 200f), selOut, "None", requiresAll: true);
            AddDistanceRangeCondition(g, farGuard, AIBlackboardVariableNames.DistanceToPlayer, AIBlackboardVariableNames.LongAttackRange, 999f);
            g.CreateStaticSubgraphNode(new Vector2(400f, 400f), GetDefaultOutputPort(farGuard), rangedPressure);

            // [2] Fall through to AggressiveArchetype
            g.CreateStaticSubgraphNode(new Vector2(800f, 200f), selOut, aggressiveArchetype);

            return g.FinalizeGraph();
        }

        // =====================================================================
        // Layer 1: Universal Root Shell (EntityShellGraph)
        // =====================================================================

        private static BuiltGraph BuildUnstuckTactic(ScriptableObject sharedBlackboard)
        {
            var g = BeginGraph(
                UnstuckTacticPath,
                "UnstuckTactic",
                sharedBlackboard,
                repeatStart: false,
                exposeSelf: true,
                storyRepresentation: "[Self] executes Unstuck tactic");

            var selector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var selOut = GetDefaultOutputPort(selector);

            var ontoGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), selOut, "None", requiresAll: true);
            AddEnumCondition(g, ontoGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.JumpOnto);
            var onto = g.CreateAction(typeof(JumpOntoPlatformAction), new Vector2(0f, 380f), GetDefaultOutputPort(ontoGuard));
            g.LinkField(onto, "Self", AIBlackboardVariableNames.Self);

            var acrossGuard = g.CreateConditionalGuard(new Vector2(360f, 200f), selOut, "None", requiresAll: true);
            AddEnumCondition(g, acrossGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.JumpAcross);
            var across = g.CreateAction(typeof(JumpAcrossGapAction), new Vector2(360f, 380f), GetDefaultOutputPort(acrossGuard));
            g.LinkField(across, "Self", AIBlackboardVariableNames.Self);

            var overGuard = g.CreateConditionalGuard(new Vector2(720f, 200f), selOut, "None", requiresAll: true);
            AddEnumCondition(g, overGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.JumpOver);
            var over = g.CreateAction(typeof(JumpOverObstacleAction), new Vector2(720f, 380f), GetDefaultOutputPort(overGuard));
            g.LinkField(over, "Self", AIBlackboardVariableNames.Self);

            var doubleGuard = g.CreateConditionalGuard(new Vector2(1080f, 200f), selOut, "None", requiresAll: true);
            AddEnumCondition(g, doubleGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.DoubleJump);
            var doubleJump = g.CreateAction(typeof(DoubleJumpEscapeAction), new Vector2(1080f, 380f), GetDefaultOutputPort(doubleGuard));
            g.LinkField(doubleJump, "Self", AIBlackboardVariableNames.Self);

            var climbGuard = g.CreateConditionalGuard(new Vector2(1440f, 200f), selOut, "None", requiresAll: true);
            AddEnumCondition(g, climbGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.WallClimb);
            var climb = g.CreateAction(typeof(WallClimbEscapeAction), new Vector2(1440f, 380f), GetDefaultOutputPort(climbGuard));
            g.LinkField(climb, "Self", AIBlackboardVariableNames.Self);

            return g.FinalizeGraph();
        }

        private static BuiltGraph BuildEntityShellGraph(ScriptableObject sharedBlackboard, BuiltGraph unstuckTactic)
        {
            var g = BeginGraph(
                EntityShellGraphPath,
                "EntityShellGraph",
                sharedBlackboard,
                repeatStart: true,
                exposeSelf: false,
                storyRepresentation: null);

            // Root 1: StartOnEvent(CombatPhaseChanged) -> Set PendingPhaseTransition = true
            var eventRoot = g.CreateStartOnEvent(new Vector2(-360f, 0f), AIBlackboardVariableNames.CombatPhaseChanged);
            g.CreateSetVariableBoolAction(new Vector2(-360f, 180f), GetDefaultOutputPort(eventRoot), AIBlackboardVariableNames.PendingPhaseTransition, true);

            // Root 2: OnStart(Repeat=true) -> Selector
            var rootSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(280f, 0f), g.StartOutputPort);
            var rootSelOut = GetDefaultOutputPort(rootSelector);

            // Branch 0 (LowerPriority, PendingPhaseTransition == true): clear flag, run optional PhaseTransitionVerb, rest
            var phaseGuard = g.CreateConditionalGuard(new Vector2(0f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            AddBoolCondition(g, phaseGuard, AIBlackboardVariableNames.PendingPhaseTransition, true);

            var phaseSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(0f, 380f), GetDefaultOutputPort(phaseGuard));
            var phaseSeqOut = GetDefaultOutputPort(phaseSeq);
            g.CreateSetVariableBoolAction(new Vector2(-260f, 560f), phaseSeqOut, AIBlackboardVariableNames.PendingPhaseTransition, false);

            var optionalVerbSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(40f, 560f), phaseSeqOut);
            var optionalVerbOut = GetDefaultOutputPort(optionalVerbSelector);
            g.CreateExecuteVerbFromVariableAction(
                new Vector2(-80f, 740f),
                optionalVerbOut,
                AIBlackboardVariableNames.PhaseTransitionVerb,
                avoidRepeat: false,
                recordAsLastVerb: false);
            var noopWait = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(200f, 740f), optionalVerbOut);
            g.SetNodeLocalFloat(noopWait, "Duration", 0.01f);

            var phaseRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(360f, 560f), phaseSeqOut);
            g.LinkField(phaseRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // Branch 1 (LowerPriority, stuck with a jump escape): abort the brain and hop out
            var unstuckGuard = g.CreateConditionalGuard(new Vector2(340f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            AddBoolCondition(g, unstuckGuard, AIBlackboardVariableNames.IsStuck, true);
            AddEnumCondition(g, unstuckGuard, AIBlackboardVariableNames.StuckEscape, StuckEscape.None, ConditionOperator.NotEqual);
            g.CreateStaticSubgraphNode(new Vector2(340f, 400f), GetDefaultOutputPort(unstuckGuard), unstuckTactic);

            // Branch 2 (LowerPriority, HasPlayerTarget == true && DistanceToPlayer <= AggroDetectionRange): Dynamic BrainGraph -> RecoveryRest
            var combatGuard = g.CreateConditionalGuard(new Vector2(680f, 200f), rootSelOut, "LowerPriority", requiresAll: true);
            AddBoolCondition(g, combatGuard, AIBlackboardVariableNames.HasPlayerTarget, true);
            AddDistanceRangeCondition(g, combatGuard, AIBlackboardVariableNames.DistanceToPlayer, 0f, AIBlackboardVariableNames.AggroDetectionRange);

            var combatSeq = g.CreateComposite(FindRequiredType("Unity.Behavior.SequenceComposite"), new Vector2(680f, 380f), GetDefaultOutputPort(combatGuard));
            var combatSeqOut = GetDefaultOutputPort(combatSeq);
            g.CreateDynamicSubgraphNode(new Vector2(540f, 560f), combatSeqOut, AIBlackboardVariableNames.BrainGraph, sharedBlackboard);

            var combatRest = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(860f, 560f), combatSeqOut);
            g.LinkField(combatRest, "Duration", AIBlackboardVariableNames.RecoveryRestDuration);

            // Branch 3 (Idle Fallback): Selector -> ExecuteVerb(IdleVerb) -> Wait(0.1f)
            var idleSelector = g.CreateComposite(FindRequiredType("Unity.Behavior.SelectorComposite"), new Vector2(1260f, 200f), rootSelOut);
            var idleSelOut = GetDefaultOutputPort(idleSelector);
            g.CreateExecuteVerbFromVariableAction(
                new Vector2(1120f, 380f),
                idleSelOut,
                AIBlackboardVariableNames.IdleVerb,
                avoidRepeat: false,
                recordAsLastVerb: false);
            var idleWait = g.CreateAction(typeof(WaitForRecoveryRestAction), new Vector2(1420f, 380f), idleSelOut);
            g.SetNodeLocalFloat(idleWait, "Duration", 0.1f);

            return g.FinalizeGraph();
        }

        // =====================================================================
        // Shared Condition Composition Helpers
        // =====================================================================

        private static void AddEnumCondition<TEnum>(
            GraphContext g,
            object guardNode,
            string variableName,
            TEnum expected,
            ConditionOperator op = ConditionOperator.Equal) where TEnum : Enum
        {
            g.AddCondition(guardNode, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonEnum(c, variableName, op, expected);
            });
        }

        private static void AddBoolCondition(GraphContext g, object guardNode, string variableName, bool expected)
        {
            g.AddCondition(guardNode, FindRequiredType("Unity.Behavior.VariableComparisonCondition"), c =>
            {
                g.LinkConditionVariableComparisonBool(c, variableName, ConditionOperator.Equal, expected);
            });
        }

        private static void AddSelfLowHealthCondition(GraphContext g, object guardNode)
        {
            g.AddCondition(guardNode, typeof(FloatAtMostCondition), c =>
            {
                g.LinkConditionField(c, "Value", AIBlackboardVariableNames.CurrentHealthRatio);
                g.LinkConditionField(c, "Threshold", AIBlackboardVariableNames.LowHealthThreshold);
            });
        }

        private static void AddDistanceRangeCondition(GraphContext g, object guardNode, string distanceVar, float minLiteral, string maxVar)
        {
            g.AddCondition(guardNode, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", distanceVar);
                g.SetConditionLocalFloat(c, "MinDistance", minLiteral);
                g.LinkConditionField(c, "MaxDistance", maxVar);
            });
        }

        private static void AddDistanceRangeCondition(GraphContext g, object guardNode, string distanceVar, string minVar, string maxVar)
        {
            g.AddCondition(guardNode, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", distanceVar);
                g.LinkConditionField(c, "MinDistance", minVar);
                g.LinkConditionField(c, "MaxDistance", maxVar);
            });
        }

        private static void AddDistanceRangeCondition(GraphContext g, object guardNode, string distanceVar, string minVar, float maxLiteral)
        {
            g.AddCondition(guardNode, typeof(DistanceInRangeCondition), c =>
            {
                g.LinkConditionField(c, "Distance", distanceVar);
                g.LinkConditionField(c, "MinDistance", minVar);
                g.SetConditionLocalFloat(c, "MaxDistance", maxLiteral);
            });
        }

        // =====================================================================
        // Graph Authoring & Reflection Plumbing
        // =====================================================================

        private static GraphContext BeginGraph(
            string assetPath,
            string assetName,
            ScriptableObject sharedBlackboard,
            bool repeatStart,
            bool exposeSelf,
            string storyRepresentation)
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

            if (!string.IsNullOrEmpty(storyRepresentation))
            {
                ConfigureSubgraphStory(graph, storyRepresentation);
            }

            return new GraphContext(assetPath, authoringType, graph, startNode, varsByName);
        }

        private static void ConfigureSubgraphStory(ScriptableObject authoringGraph, string story)
        {
            var storyInfoType = FindRequiredType("Unity.Behavior.StoryInfo");
            var variableInfoType = FindRequiredType("Unity.Behavior.VariableInfo");
            var serializableType = FindRequiredType("Unity.Behavior.GraphFramework.SerializableType");

            var storyInfo = Activator.CreateInstance(storyInfoType);
            SetPropertyOrField(storyInfo, "Story", story);

            var storyVarNames = new List<string> { AIBlackboardVariableNames.Self };
            SetPropertyOrField(storyInfo, "StoryVariableNames", storyVarNames);

            var selfVarInfo = Activator.CreateInstance(variableInfoType);
            SetPropertyOrField(selfVarInfo, "Name", AIBlackboardVariableNames.Self);
            var gameObjectSerializableType = Activator.CreateInstance(serializableType, new object[] { typeof(GameObject) });
            SetPropertyOrField(selfVarInfo, "Type", gameObjectSerializableType);

            var varListType = typeof(List<>).MakeGenericType(variableInfoType);
            var varList = Activator.CreateInstance(varListType) as IList;
            varList?.Add(selfVarInfo);
            SetPropertyOrField(storyInfo, "Variables", varList);

            SetPropertyOrField(authoringGraph, "Story", storyInfo);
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

            public object CreateTypedVerbAction(
                Type executeActionType,
                Vector2 position,
                object parentOutputPort,
                bool avoidRepeat,
                bool recordAsLastVerb)
            {
                var node = this.CreateAction(executeActionType, position, parentOutputPort);
                this.LinkField(node, "Self", AIBlackboardVariableNames.Self);
                if (avoidRepeat || recordAsLastVerb)
                {
                    this.LinkField(node, "LastExecutedVerb", AIBlackboardVariableNames.LastExecutedVerb);
                }

                this.SetNodeLocalBool(node, "AvoidRepeat", avoidRepeat);
                this.SetNodeLocalBool(node, "RecordAsLastVerb", recordAsLastVerb);
                return node;
            }

            public object CreateExecuteVerbFromVariableAction(
                Vector2 position,
                object parentOutputPort,
                string verbVariableName,
                bool avoidRepeat,
                bool recordAsLastVerb)
            {
                var node = this.CreateAction(typeof(ExecuteVerbAction), position, parentOutputPort);
                this.LinkField(node, "Self", AIBlackboardVariableNames.Self);
                this.LinkField(node, "Verb", verbVariableName);
                if (avoidRepeat || recordAsLastVerb)
                {
                    this.LinkField(node, "LastExecutedVerb", AIBlackboardVariableNames.LastExecutedVerb);
                }

                this.SetNodeLocalBool(node, "AvoidRepeat", avoidRepeat);
                this.SetNodeLocalBool(node, "RecordAsLastVerb", recordAsLastVerb);
                return node;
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

            public object CreateStaticSubgraphNode(Vector2 position, object parentOutputPort, BuiltGraph subgraph)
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

                SetPropertyOrField(node, "m_SubgraphAuthoringAsset", subgraph.Authoring);
                SetPropertyOrField(node, "ShowStaticSubgraphRepresentation", true);

                InvokeMethod(node, "EnsureFieldValuesAreUpToDate");
                this.LinkSubgraphExposedVariables(node, subgraph.Authoring);

                return node;
            }

            public object CreateDynamicSubgraphNode(
                Vector2 position,
                object parentOutputPort,
                string subgraphVariableName,
                ScriptableObject requiredBlackboard)
            {
                var runSubgraphType = FindRequiredType("Unity.Behavior.RunSubgraph");
                var info = this.getNodeInfoMethod.Invoke(null, new object[] { runSubgraphType });
                var modelType = ResolveModelType(info) ?? FindRequiredType("Unity.Behavior.SubgraphNodeModel");
                var node = this.createNodeMethod.Invoke(this.graph, new[] { modelType, (object)position, parentOutputPort, new[] { info } });

                var brainVar = this.RequireVariable(subgraphVariableName);
                var subgraphField = GetOrCreateNodeField(node, "Subgraph", typeof(BehaviorGraph));
                SetPropertyOrField(subgraphField, "LinkedVariable", brainVar);

                var bbAuthoringType = FindRequiredType("Unity.Behavior.BehaviorBlackboardAuthoringAsset");
                var bbField = GetOrCreateNodeField(node, "Blackboard", bbAuthoringType);
                var typedVarOpen = FindRequiredType("Unity.Behavior.GraphFramework.TypedVariableModel`1");
                var typedBbVarType = typedVarOpen.MakeGenericType(bbAuthoringType);
                var inlineBbVar = Activator.CreateInstance(typedBbVarType);
                SetPropertyOrField(inlineBbVar, "ID", GenerateGuid());
                SetPropertyOrField(inlineBbVar, "Name", "Blackboard");
                SetPropertyOrField(inlineBbVar, "m_Value", requiredBlackboard);
                SetPropertyOrField(bbField, "LinkedVariable", inlineBbVar);

                // Validate now so UpdateIsDynamic() sets m_IsDynamic = true and switches NodeType to RunSubgraphDynamic.
                InvokeMethod(node, "OnValidate");

                var isDynamic = GetPropertyOrField(node, "IsDynamic") as bool? ?? false;
                if (!isDynamic)
                {
                    throw new InvalidOperationException($"Dynamic subgraph node failed to transition to IsDynamic=true on {this.assetPath}.");
                }

                // Override all exposed AICombatBlackboard variables for bidirectional runtime sync.
                this.LinkSubgraphVariablesFromBlackboard(node, requiredBlackboard);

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
                else
                {
                    SetPropertyOrField(field, "LocalValue", new BlackboardVariable<float> { Value = value });
                }
            }

            public void SetNodeLocalBool(object node, string fieldName, bool value)
            {
                var field = GetOrCreateNodeField(node, fieldName, typeof(bool));
                var localVal = GetPropertyOrField(field, "LocalValue") as BlackboardVariable;
                if (localVal != null)
                {
                    localVal.ObjectValue = value;
                }
                else
                {
                    SetPropertyOrField(field, "LocalValue", new BlackboardVariable<bool> { Value = value });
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
                else
                {
                    SetPropertyOrField(field, "LocalValue", new BlackboardVariable<float> { Value = value });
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

            public void LinkConditionVariableComparisonEnum<TEnum>(
                object condModel,
                string variableName,
                ConditionOperator op,
                TEnum comparisonValue) where TEnum : Enum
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
                SetPropertyOrField(cmpField, "LocalValue", new BlackboardVariable<TEnum> { Value = comparisonValue });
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
