using System.Collections.Generic;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rewards;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialog
{
    public static class LanternKeeperConversationBuilder
    {
        public const string AssetPath = "Assets/Runtime/Dialog/Conversations/LanternKeeper.conversation";

        public const string RewardServicePath = "Assets/Runtime/Rewards/Reward Service.asset";

        public const string SpeakerPath = "Assets/Runtime/Dialog/Speakers/Lantern Keeper.asset";

        private const string PlayerServicePath = "Assets/Runtime/PlayerCharacter/Player Service.asset";

        private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

        public static RewardService EnsureRewardService()
        {
            var directory = Path.GetDirectoryName(RewardServicePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            var service = AssetDatabase.LoadAssetAtPath<RewardService>(RewardServicePath);
            if (service == null)
            {
                service = ScriptableObject.CreateInstance<RewardService>();
                AssetDatabase.CreateAsset(service, RewardServicePath);
            }

            var players = AssetDatabase.LoadAssetAtPath<ScriptablePlayerService>(PlayerServicePath);
            var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var serialized = new SerializedObject(service);
            var changed = Assign(serialized.FindProperty("playerService"), players);
            changed |= Assign(serialized.FindProperty("signalBus"), bus);
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }

            return service;
        }

        public static ConversationAsset EnsureAsset()
        {
            var rewards = EnsureRewardService();
            var speaker = EnsureSpeaker();
            var graph = LoadOrReplaceGraph();
            if (IsEmpty(graph) || !HasInvoke(graph))
            {
                graph.UndoBeginRecordGraph("Build Lantern Keeper");
                try
                {
                    Clear(graph);
                    Build(graph, rewards, speaker);
                    GraphDatabase.SaveGraph(graph);
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }

            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<ConversationAsset>(AssetPath);
        }

        public static void WireEventScene()
        {
            EnsureAsset();

            const string scenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var conversation = AssetDatabase.LoadAssetAtPath<ConversationAsset>(AssetPath);
            var rewards = AssetDatabase.LoadAssetAtPath<RewardService>(RewardServicePath);
            if (conversation == null || !EditorUtility.IsPersistent(conversation))
            {
                throw new System.InvalidOperationException(
                    "Lantern Keeper conversation did not import at " + AssetPath);
            }

            if (rewards == null)
            {
                throw new System.InvalidOperationException("Reward Service did not import.");
            }

            var npc = Object.FindAnyObjectByType<EventNpcInteractable>();
            if (npc == null)
            {
                throw new System.InvalidOperationException("EventNpcInteractable missing in Event.unity.");
            }

            var serialized = new SerializedObject(npc);
            Assign(serialized.FindProperty("conversation"), conversation);
            Assign(serialized.FindProperty("rewardService"), rewards);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (serialized.FindProperty("conversation").objectReferenceValue == null
                || serialized.FindProperty("rewardService").objectReferenceValue == null)
            {
                throw new System.InvalidOperationException("Event NPC did not keep the conversation or reward service.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new System.InvalidOperationException("Failed to save Event.unity.");
            }
        }

        private static ConversationGraph LoadOrReplaceGraph()
        {
            var directory = Path.GetDirectoryName(AssetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            if (File.Exists(AssetPath))
            {
                var text = File.ReadAllText(AssetPath);
                if (text.Contains("class: EffectNode")
                    || text.Contains("class: CallNode")
                    || text.Contains("class: EndNode")
                    || !text.Contains("__option_Name")
                    || !text.Contains("__option_Verb"))
                {
                    return RecreatePreservingGuid();
                }
            }

            return GraphDatabase.LoadGraph<ConversationGraph>(AssetPath)
                ?? GraphDatabase.CreateGraph<ConversationGraph>(AssetPath);
        }

        private static ConversationGraph RecreatePreservingGuid()
        {
            var metaPath = AssetPath + ".meta";
            var meta = File.Exists(metaPath) ? File.ReadAllText(metaPath) : null;
            AssetDatabase.DeleteAsset(AssetPath);
            var graph = GraphDatabase.CreateGraph<ConversationGraph>(AssetPath);
            if (meta != null)
            {
                File.WriteAllText(metaPath, meta);
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
                graph = GraphDatabase.LoadGraph<ConversationGraph>(AssetPath) ?? graph;
            }

            return graph;
        }

        private static bool Assign(SerializedProperty property, Object value)
        {
            if (property == null)
            {
                throw new System.InvalidOperationException("Missing serialized property.");
            }

            if (property.objectReferenceValue == value)
            {
                return false;
            }

            property.objectReferenceValue = value;
            return true;
        }

        private static bool IsEmpty(ConversationGraph graph)
        {
            if (graph == null)
            {
                return false;
            }

            foreach (var _ in graph.GetNodes())
            {
                return false;
            }

            return true;
        }

        private static bool HasInvoke(ConversationGraph graph)
        {
            if (graph == null)
            {
                return false;
            }

            foreach (var node in graph.GetNodes())
            {
                if (node is InvokeNode)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Clear(ConversationGraph graph)
        {
            var nodes = new List<INode>();
            foreach (var node in graph.GetNodes())
            {
                nodes.Add(node);
            }

            for (var i = 0; i < nodes.Count; i++)
            {
                graph.RemoveNode(nodes[i]);
            }
        }

        private static Speaker EnsureSpeaker()
        {
            var directory = Path.GetDirectoryName(SpeakerPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            var speaker = AssetDatabase.LoadAssetAtPath<Speaker>(SpeakerPath);
            if (speaker == null)
            {
                speaker = ScriptableObject.CreateInstance<Speaker>();
                AssetDatabase.CreateAsset(speaker, SpeakerPath);
            }

            var serialized = new SerializedObject(speaker);
            var changed = AssignString(serialized.FindProperty("displayName"), "The Lantern Keeper");
            changed |= AssignString(serialized.FindProperty("role"), "One light left");
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }

            return speaker;
        }

        private static bool AssignString(SerializedProperty property, string value)
        {
            if (property == null)
            {
                throw new System.InvalidOperationException("Missing serialized property.");
            }

            if (property.stringValue == value)
            {
                return false;
            }

            property.stringValue = value;
            return true;
        }

        private static void Build(ConversationGraph graph, RewardService rewards, Speaker speaker)
        {
            var start = new StartNode { Position = new Vector2(0f, 0f) };
            graph.AddNode(start);

            var beat = new BeatNode { Position = new Vector2(280f, 0f) };
            graph.AddNode(beat);
            Set(beat, ConversationPorts.Name, "What you carry");
            Set(beat, ConversationPorts.Speaker, speaker);
            Set(beat, ConversationPorts.Line, LanternKeeperChoices.Line);
            Set(beat, ConversationPorts.Width, BeatWidth.Default);
            beat.ApplyTitle();
            graph.Connect(start.GetOutputPortByName(ConversationPorts.Next), beat.GetInputPortByName(ConversationPorts.In));

            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Grudge,
                LanternKeeperChoices.GrudgeReply,
                rewards.GrantWeaponUpgrade,
                new Vector2(680f, 180f));
            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Wound,
                LanternKeeperChoices.WoundReply,
                rewards.GrantSustain,
                new Vector2(680f, 0f));
            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Nothing,
                LanternKeeperChoices.NothingReply,
                rewards.GrantAbilityUpgrade,
                new Vector2(680f, -180f));
        }

        private static void LinkChoice(
            ConversationGraph graph,
            BeatNode beat,
            string label,
            string reply,
            UnityAction grant,
            Vector2 invokePosition)
        {
            beat.CreateBlockNode<ChoiceNode>();
            var choice = beat.GetBlock(beat.BlockCount - 1) as ChoiceNode;
            Set(choice, ConversationPorts.Label, label);
            Set(choice, ConversationPorts.Reply, reply);

            var invoke = new InvokeNode { Position = invokePosition };
            graph.AddNode(invoke);
            var action = new UnityEvent();
            UnityEventTools.AddPersistentListener(action, grant);
            Set(invoke, ConversationPorts.Invoke, action);

            graph.Connect(choice.GetOutputPortByName(ConversationPorts.Next), invoke.GetInputPortByName(ConversationPorts.In));
        }

        private static void Set<T>(Node node, string optionName, T value)
        {
            var option = node.GetNodeOptionByName(optionName);
            if (option == null || !option.TrySetValue(value))
            {
                throw new System.InvalidOperationException($"Could not set {optionName} on {node.GetType().Name}.");
            }
        }
    }
}
