#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Boss
{
    /// <summary>
    /// Builds Assets/Runtime/Boss/BossCombat.asset and wires BehaviorGraphAgent on Boss.prefab.
    /// </summary>
    public static class CreateBossCombatGraph
    {
        private const string GraphPath = "Assets/Runtime/Boss/BossCombat.asset";
        private const string PrefabPath = "Assets/Runtime/Boss/Boss.prefab";

        [MenuItem("Tools/Boss/Create Or Refresh Boss Combat Graph")]
        public static void RunMenu()
        {
            Debug.Log($"[CreateBossCombatGraph] {BuildAndWire()}");
        }

        public static string BuildAndWire()
        {
            var log = new StringBuilder();
            try
            {
                var authoringType = FindType("Unity.Behavior.BehaviorAuthoringGraph");
                if (authoringType == null)
                {
                    return "FAIL: BehaviorAuthoringGraph type not found";
                }

                var nodeRegistryType = FindType("Unity.Behavior.NodeRegistry");
                var getInfo = nodeRegistryType?.GetMethod(
                    "GetInfo",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                    null,
                    new[] { typeof(Type) },
                    null);
                if (getInfo == null)
                {
                    return "FAIL: NodeRegistry.GetInfo not found";
                }

                AssetDatabase.DeleteAsset(GraphPath);

                var graph = ScriptableObject.CreateInstance(authoringType);
                graph.name = "BossCombat";
                AssetDatabase.CreateAsset(graph, GraphPath);

                authoringType.GetMethod("EnsureAuthoringDataIsUpToDate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?.Invoke(graph, null);

                var createNode = FindCreateNode(authoringType);
                if (createNode == null)
                {
                    return "FAIL: CreateNode not found";
                }

                var startNode = GetFirstRoot(graph, authoringType);
                if (startNode == null)
                {
                    return "FAIL: Start node missing";
                }

                startNode.GetType().GetField("Repeat", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?.SetValue(startNode, true);

                var startOutput = GetDefaultOutputPort(startNode);
                var sequenceNodeModelType = FindType("Unity.Behavior.GraphFramework.SequenceNodeModel")
                    ?? FindType("Unity.Behavior.SequenceNodeModel");
                if (sequenceNodeModelType == null)
                {
                    return "FAIL: SequenceNodeModel type not found";
                }

                object sequence;
                try
                {
                    sequence = createNode.Invoke(graph, new object[] { sequenceNodeModelType, new Vector2(240f, 0f), startOutput, null });
                }
                catch (Exception ex)
                {
                    return "FAIL create sequence: " + Unwrap(ex);
                }

                if (sequence == null)
                {
                    return "FAIL: sequence node null";
                }

                log.Append("sequence=").Append(sequence.GetType().Name).Append(';');

                var addToSequence = FindMethod(authoringType, "AddNodeToSequence");
                var waitType = FindType("Unity.Behavior.WaitAction");
                var bossActionType = typeof(BossRunAttackAction);

                var steps = new (Type runtimeType, object value, string field, Type fieldType)[]
                {
                    (waitType, 1.5f, "SecondsToWait", typeof(float)),
                    (bossActionType, BossAttackKind.Slash, "AttackKind", typeof(BossAttackKind)),
                    (waitType, 1.25f, "SecondsToWait", typeof(float)),
                    (bossActionType, BossAttackKind.Slam, "AttackKind", typeof(BossAttackKind)),
                    (waitType, 1.25f, "SecondsToWait", typeof(float)),
                    (bossActionType, BossAttackKind.Charge, "AttackKind", typeof(BossAttackKind)),
                };

                for (var i = 0; i < steps.Length; i++)
                {
                    var step = steps[i];
                    if (step.runtimeType == null)
                    {
                        return $"FAIL: runtime type missing at step {i}";
                    }

                    var info = getInfo.Invoke(null, new object[] { step.runtimeType });
                    if (info == null)
                    {
                        return $"FAIL: NodeInfo missing for {step.runtimeType.Name}";
                    }

                    var modelType = ResolveModelType(info);
                    if (modelType == null)
                    {
                        modelType = FindType("Unity.Behavior.ActionNodeModel");
                    }

                    object node;
                    try
                    {
                        node = createNode.Invoke(graph, new object[] { modelType, new Vector2(480f, i * 80f), null, new object[] { info } });
                    }
                    catch (Exception ex)
                    {
                        return $"FAIL create step {i} ({step.runtimeType.Name}): " + Unwrap(ex);
                    }

                    SetNodeField(node, step.field, step.value, step.fieldType);

                    if (addToSequence != null)
                    {
                        try
                        {
                            addToSequence.Invoke(graph, new[] { node, sequence, i });
                        }
                        catch (Exception ex)
                        {
                            return $"FAIL AddNodeToSequence step {i}: " + Unwrap(ex);
                        }
                    }
                }

                var buildRuntime = authoringType.GetMethod("BuildRuntimeGraph", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object runtimeGraph;
                try
                {
                    runtimeGraph = buildRuntime?.Invoke(graph, new object[] { true });
                }
                catch (Exception ex)
                {
                    return "FAIL BuildRuntimeGraph: " + Unwrap(ex);
                }

                EditorUtility.SetDirty(graph);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(GraphPath);

                var runtime = AssetDatabase.LoadAllAssetsAtPath(GraphPath)
                    .OfType<ScriptableObject>()
                    .FirstOrDefault(a => a.GetType().Name == "BehaviorGraph" && !ReferenceEquals(a, graph));
                if (runtime == null && runtimeGraph is ScriptableObject so)
                {
                    runtime = so;
                }

                if (runtime == null)
                {
                    return "FAIL: runtime BehaviorGraph missing. " + log;
                }

                WirePrefab(runtime);
                AssetDatabase.SaveAssets();
                return $"OK graph={GraphPath} runtime={runtime.name} steps={steps.Length} {log}";
            }
            catch (Exception ex)
            {
                return "FAIL: " + Unwrap(ex);
            }
        }

        private static void WirePrefab(ScriptableObject runtime)
        {
            var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (prefabRoot.GetComponent<BossAttackFeedback>() == null)
                {
                    prefabRoot.AddComponent<BossAttackFeedback>();
                }

                var controller = prefabRoot.GetComponent<BossController>();
                if (controller != null)
                {
                    var feedback = prefabRoot.GetComponent<BossAttackFeedback>();
                    var soController = new SerializedObject(controller);
                    var attackFeedbackProp = soController.FindProperty("attackFeedback");
                    if (attackFeedbackProp != null)
                    {
                        attackFeedbackProp.objectReferenceValue = feedback;
                    }

                    var legacyProp = soController.FindProperty("useLegacyBrainFallback");
                    if (legacyProp != null)
                    {
                        legacyProp.boolValue = false;
                    }

                    soController.ApplyModifiedPropertiesWithoutUndo();
                }

                var agentType = FindType("Unity.Behavior.BehaviorGraphAgent");
                var agent = prefabRoot.GetComponent(agentType);
                if (agent == null)
                {
                    agent = prefabRoot.AddComponent(agentType);
                }

                agentType.GetProperty("Graph", BindingFlags.Instance | BindingFlags.Public)
                    ?.SetValue(agent, runtime);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static MethodInfo FindCreateNode(Type authoringType)
        {
            foreach (var type in new[] { authoringType }.Concat(GetBaseTypes(authoringType)))
            {
                var method = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m =>
                        m.Name == "CreateNode"
                        && m.GetParameters().Length == 4
                        && m.GetParameters()[0].ParameterType == typeof(Type));
                if (method != null)
                {
                    return method;
                }
            }

            return null;
        }

        private static MethodInfo FindMethod(Type type, string name)
        {
            foreach (var t in new[] { type }.Concat(GetBaseTypes(type)))
            {
                var method = t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method != null)
                {
                    return method;
                }
            }

            return null;
        }

        private static object GetFirstRoot(object graph, Type authoringType)
        {
            var rootsProp = authoringType.GetProperty("Roots", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?? FindMethodProp(authoringType, "Roots");
            var roots = rootsProp?.GetValue(graph) as System.Collections.IEnumerable;
            if (roots == null)
            {
                return null;
            }

            foreach (var root in roots)
            {
                return root;
            }

            return null;
        }

        private static PropertyInfo FindMethodProp(Type type, string name)
        {
            foreach (var t in GetBaseTypes(type))
            {
                var prop = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null)
                {
                    return prop;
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
                return ok ? args[0] : null;
            }

            var prop = node.GetType().GetProperty("OutputPortModels", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var ports = prop?.GetValue(node) as System.Collections.IEnumerable;
            if (ports == null)
            {
                return null;
            }

            foreach (var port in ports)
            {
                return port;
            }

            return null;
        }

        private static void SetNodeField(object node, string fieldName, object value, Type valueType)
        {
            if (node == null)
            {
                return;
            }

            var methods = node.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var setField = methods.FirstOrDefault(m =>
                m.Name == "SetField" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2);
            if (setField != null)
            {
                setField.MakeGenericMethod(valueType).Invoke(node, new[] { fieldName, value });
            }
        }

        private static Type ResolveModelType(object nodeInfo)
        {
            var modelTypeProp = nodeInfo.GetType().GetProperty("ModelType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?? nodeInfo.GetType().GetField("ModelType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) as MemberInfo;
            object modelTypeObj = null;
            if (modelTypeProp is PropertyInfo pi)
            {
                modelTypeObj = pi.GetValue(nodeInfo);
            }
            else if (nodeInfo.GetType().GetField("ModelType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is { } fi)
            {
                modelTypeObj = fi.GetValue(nodeInfo);
            }

            if (modelTypeObj is Type t)
            {
                return t;
            }

            var typeProp = modelTypeObj?.GetType().GetProperty("Type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return typeProp?.GetValue(modelTypeObj) as Type;
        }

        private static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    var type = assembly.GetType(fullName);
                    if (type != null)
                    {
                        return type;
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                }
            }

            return null;
        }

        private static System.Collections.Generic.IEnumerable<Type> GetBaseTypes(Type type)
        {
            for (var current = type.BaseType; current != null; current = current.BaseType)
            {
                yield return current;
            }
        }

        private static string Unwrap(Exception ex)
        {
            while (ex is TargetInvocationException { InnerException: not null } tie)
            {
                ex = tie.InnerException;
            }

            return ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace;
        }
    }
}
#endif
