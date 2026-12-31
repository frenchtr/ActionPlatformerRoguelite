using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.AI
{
    public class EliteCombatGraphPlayModeTests
    {
        private const string ElitePrefabPath = "Assets/Runtime/Content/Encounters/Elite/Elite.prefab";

        [UnityTest]
        public IEnumerator Elite_WithPlayerInCloseRange_EvaluatesSubgraphAndExecutesCombatMove()
        {
#if !UNITY_EDITOR
            Assert.Ignore("Prefab loading via AssetDatabase requires UNITY_EDITOR.");
            yield break;
#else
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TestFloor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(60f, 1f, 10f);

            var player = new GameObject("TestPlayer");
            player.transform.position = new Vector3(2.2f, 0f, 0f);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ElitePrefabPath);
            Assert.That(prefab, Is.Not.Null, $"Could not load Elite prefab at {ElitePrefabPath}");

            var elite = Object.Instantiate(prefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
            try
            {
                var targetSensor = elite.GetComponent<PlayerTargetSensor>();
                var agent = elite.GetComponent<BehaviorGraphAgent>();
                Assert.That(targetSensor, Is.Not.Null);
                Assert.That(agent, Is.Not.Null);

                targetSensor.SetPlayerTarget(player.transform);

                AIVerbBase executedVerb = null;
                var observedDistance = 999f;
                var deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (agent.GetVariable<float>(AIBlackboardVariableNames.DistanceToPlayer, out var distVar))
                    {
                        observedDistance = distVar.Value;
                    }

                    if (agent.GetVariable<AIVerbBase>(AIBlackboardVariableNames.LastExecutedVerb, out var verbVar)
                        && verbVar.Value != null)
                    {
                        executedVerb = verbVar.Value;
                        break;
                    }

                    yield return null;
                }

                Assert.That(
                    observedDistance,
                    Is.LessThan(5f),
                    $"Expected DistanceToPlayer to reflect nearby player, got {observedDistance}");
                Assert.That(
                    executedVerb,
                    Is.Not.Null,
                    "Elite walked up to the player without executing any subgraph combat verb.");
            }
            finally
            {
                if (elite != null)
                {
                    Object.Destroy(elite);
                }

                if (player != null)
                {
                    Object.Destroy(player);
                }

                if (floor != null)
                {
                    Object.Destroy(floor);
                }
            }
#endif
        }
    }
}
