using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using Unity.Behavior;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class AIGraphBlackboardSharingTests
    {
        private static readonly string[] EntityGraphPaths =
        {
            "Assets/Runtime/Content/Encounters/Elite/EliteBrain.asset",
            "Assets/Runtime/Content/Encounters/Boss/BossBrain.asset",
            "Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/AggressiveArchetype.asset",
            "Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/DefensiveArchetype.asset",
            "Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/SupportiveArchetype.asset",
            "Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/BalancedArchetype.asset",
        };

        private static readonly string[] SharedSensorVariables =
        {
            AIBlackboardVariableNames.Self,
            AIBlackboardVariableNames.PlayerTarget,
            AIBlackboardVariableNames.HasPlayerTarget,
            AIBlackboardVariableNames.DistanceToPlayer,
            AIBlackboardVariableNames.VerticalOffsetToPlayer,
            AIBlackboardVariableNames.IsPlayerElevated,
            AIBlackboardVariableNames.IsStuck,
            AIBlackboardVariableNames.StuckEscape,
            AIBlackboardVariableNames.DistanceToFacingWall,
            AIBlackboardVariableNames.PlayerCornerednessRatio,
            AIBlackboardVariableNames.CurrentHealthRatio,
            AIBlackboardVariableNames.CurrentCombatPhase,
            AIBlackboardVariableNames.LastExecutedVerb,
            AIBlackboardVariableNames.MeleeAttackRange,
            AIBlackboardVariableNames.LongAttackRange,
            AIBlackboardVariableNames.RecoveryRestDuration,
        };

        [TestCaseSource(nameof(EntityGraphPaths))]
        public void SubgraphModules_ShareRootBlackboardVariableInstances(string graphPath)
        {
            var graph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(graphPath);
            Assert.That(graph, Is.Not.Null, $"Could not load BehaviorGraph at {graphPath}");

            var graphsField = typeof(BehaviorGraph).GetField(
                "Graphs",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(graphsField, Is.Not.Null, "BehaviorGraph.Graphs field not found");

            var modules = graphsField.GetValue(graph) as IList;
            Assert.That(modules, Is.Not.Null);
            Assert.That(modules.Count, Is.GreaterThan(1), $"{graphPath} should compile at least one subgraph module");

            var rootVars = CollectNamedVariables(modules[0]);
            Assert.That(rootVars, Does.ContainKey(AIBlackboardVariableNames.DistanceToPlayer));

            for (var i = 1; i < modules.Count; i++)
            {
                var subVars = CollectNamedVariables(modules[i]);
                foreach (var varName in SharedSensorVariables)
                {
                    if (!subVars.TryGetValue(varName, out var subVar))
                    {
                        continue;
                    }

                    Assert.That(
                        rootVars.TryGetValue(varName, out var rootVar),
                        Is.True,
                        $"{graphPath}: RootGraph missing variable '{varName}' present in subgraph module {i}");
                    Assert.That(
                        ReferenceEquals(rootVar, subVar),
                        Is.True,
                        $"{graphPath}: Subgraph module {i} has a disconnected copy of '{varName}' instead of sharing RootGraph's BlackboardVariable instance.");
                }
            }
        }

        private static Dictionary<string, BlackboardVariable> CollectNamedVariables(object graphModule)
        {
            var result = new Dictionary<string, BlackboardVariable>();
            var moduleType = graphModule.GetType();
            var bbRefField = moduleType.GetField(
                "BlackboardReference",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var bbRef = bbRefField?.GetValue(graphModule) as BlackboardReference;
            Assert.That(bbRef, Is.Not.Null, "BehaviorGraphModule.BlackboardReference was null");

            CollectFromReference(bbRef, result);

            var groupRefsField = moduleType.GetField(
                "BlackboardGroupReferences",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (groupRefsField?.GetValue(graphModule) is IList groupRefs)
            {
                for (var i = 0; i < groupRefs.Count; i++)
                {
                    if (groupRefs[i] is BlackboardReference groupRef)
                    {
                        CollectFromReference(groupRef, result);
                    }
                }
            }

            return result;
        }

        private static void CollectFromReference(
            BlackboardReference reference,
            Dictionary<string, BlackboardVariable> into)
        {
            var blackboard = reference?.Blackboard;
            if (blackboard == null)
            {
                return;
            }

            foreach (var variable in blackboard.Variables)
            {
                if (variable != null && !string.IsNullOrEmpty(variable.Name))
                {
                    into[variable.Name] = variable;
                }
            }
        }
    }
}
