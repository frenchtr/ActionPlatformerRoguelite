using System.Collections.Generic;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    public static class BoonSwapConversationBuilder
    {
        public const string TradePath = "Assets/Runtime/Content/Dialogs/Conversations/The Broker.conversation";

        public const string NothingPath = "Assets/Runtime/Content/Dialogs/Conversations/The Broker Has Nothing.conversation";

        public const string SpeakerPath = "Assets/Runtime/Content/Dialogs/Speakers/The Broker.asset";

        public const string ServicePath = "Assets/Runtime/Content/Events/Boon Swap Service.asset";

        public const string ScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";

        private const string PlayerServicePath = "Assets/Runtime/Content/Players/Player Service.asset";

        private const string SignalBusPath = "Assets/Runtime/Content/Core/Signals/Scriptable Signal Bus.asset";

        private const string RecipePath = "Assets/Runtime/Content/Runs/Resources/DefaultRunRoomSequenceRecipe.asset";

        public static void EnsureWired()
        {
            var trade = EnsureTrade();
            var nothing = EnsureNothing();
            var service = EnsureService();
            EnsureScene(trade, nothing, service);
            EnsureBuildSettings();
            EnsureRecipe();
            AssetDatabase.SaveAssets();
        }

        public static ConversationAsset EnsureTrade()
        {
            var service = EnsureService();
            var speaker = EnsureSpeaker();
            var graph = LoadGraph(TradePath);
            if (IsEmpty(graph) || !HasInvoke(graph))
            {
                graph.UndoBeginRecordGraph("Build The Broker");
                try
                {
                    Clear(graph);
                    BuildTrade(graph, service, speaker);
                    GraphDatabase.SaveGraph(graph);
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }

            AssetDatabase.ImportAsset(TradePath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<ConversationAsset>(TradePath);
        }

        public static ConversationAsset EnsureNothing()
        {
            var speaker = EnsureSpeaker();
            var graph = LoadGraph(NothingPath);
            if (IsEmpty(graph))
            {
                graph.UndoBeginRecordGraph("Build The Broker Has Nothing");
                try
                {
                    Clear(graph);
                    BuildNothing(graph, speaker);
                    GraphDatabase.SaveGraph(graph);
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }

            AssetDatabase.ImportAsset(NothingPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<ConversationAsset>(NothingPath);
        }

        public static BoonSwapService EnsureService()
        {
            var directory = Path.GetDirectoryName(ServicePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            var service = AssetDatabase.LoadAssetAtPath<BoonSwapService>(ServicePath);
            if (service == null)
            {
                service = ScriptableObject.CreateInstance<BoonSwapService>();
                AssetDatabase.CreateAsset(service, ServicePath);
            }

            var players = AssetDatabase.LoadAssetAtPath<ScriptablePlayerService>(PlayerServicePath);
            var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var rewards = AssetDatabase.LoadAssetAtPath<RewardService>("Assets/Runtime/Content/Rewards/Reward Service.asset");
            var serialized = new SerializedObject(service);
            var changed = Assign(serialized.FindProperty("playerService"), players);
            changed |= Assign(serialized.FindProperty("signalBus"), bus);
            changed |= Assign(serialized.FindProperty("rewardService"), rewards);
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }

            return service;
        }

        private static void EnsureScene(ConversationAsset trade, ConversationAsset nothing, BoonSwapService service)
        {
            if (trade == null || !EditorUtility.IsPersistent(trade))
            {
                throw new System.InvalidOperationException("Broker conversation did not import at " + TradePath);
            }

            if (nothing == null || !EditorUtility.IsPersistent(nothing))
            {
                throw new System.InvalidOperationException("Empty conversation did not import at " + NothingPath);
            }

            if (!File.Exists(ScenePath))
            {
                throw new System.InvalidOperationException("Event.unity is missing at " + ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            trade = AssetDatabase.LoadAssetAtPath<ConversationAsset>(TradePath);
            nothing = AssetDatabase.LoadAssetAtPath<ConversationAsset>(NothingPath);
            service = AssetDatabase.LoadAssetAtPath<BoonSwapService>(ServicePath);
            var npc = Object.FindAnyObjectByType<EventNpcInteractable>();
            if (npc == null)
            {
                throw new System.InvalidOperationException("EventNpcInteractable missing in Event.unity.");
            }

            if (trade == null || nothing == null || service == null)
            {
                throw new System.InvalidOperationException(
                    "Broker assets were not loaded after the scene opened.");
            }

            npc.gameObject.name = "Broker";
            var serialized = new SerializedObject(npc);
            Assign(serialized.FindProperty("conversation"), trade);
            Assign(serialized.FindProperty("emptyConversation"), nothing);
            Assign(serialized.FindProperty("swapService"), service);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (serialized.FindProperty("conversation").objectReferenceValue == null
                || serialized.FindProperty("emptyConversation").objectReferenceValue == null
                || serialized.FindProperty("swapService").objectReferenceValue == null)
            {
                throw new System.InvalidOperationException("Broker NPC did not keep the trade, the empty conversation, or the swap service.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new System.InvalidOperationException("Failed to save Event.unity.");
            }
        }

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureRecipe()
        {
            var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(RecipePath);
            if (recipe == null)
            {
                throw new System.InvalidOperationException("Default run recipe is missing.");
            }

            var serialized = new SerializedObject(recipe);
            var pools = serialized.FindProperty("midRoomPools");
            for (var i = 0; i < pools.arraySize; i++)
            {
                var pool = pools.GetArrayElementAtIndex(i);
                if (pool.FindPropertyRelative("roomType").enumValueIndex != (int)RoomType.Event)
                {
                    continue;
                }

                var scenes = pool.FindPropertyRelative("scenes");
                for (var s = 0; s < scenes.arraySize; s++)
                {
                    if (scenes.GetArrayElementAtIndex(s).FindPropertyRelative("sceneName").stringValue == "Event")
                    {
                        return;
                    }
                }

                scenes.InsertArrayElementAtIndex(scenes.arraySize);
                var added = scenes.GetArrayElementAtIndex(scenes.arraySize - 1);
                added.FindPropertyRelative("sceneName").stringValue = "Event";
                added.FindPropertyRelative("assetGuid").stringValue = string.Empty;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(recipe);
                return;
            }

            throw new System.InvalidOperationException("The run recipe has no Event pool.");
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
            var changed = AssignString(serialized.FindProperty("displayName"), "The Broker");
            changed |= AssignString(serialized.FindProperty("role"), "One for another");
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }

            return speaker;
        }

        private static ConversationGraph LoadGraph(string assetPath)
        {
            var directory = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            return GraphDatabase.LoadGraph<ConversationGraph>(assetPath)
                ?? GraphDatabase.CreateGraph<ConversationGraph>(assetPath);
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

        private static void BuildTrade(ConversationGraph graph, BoonSwapService service, Speaker speaker)
        {
            var start = new StartNode { Position = new Vector2(0f, 0f) };
            graph.AddNode(start);

            var beat = new BeatNode { Position = new Vector2(280f, 0f) };
            graph.AddNode(beat);
            Set(beat, ConversationPorts.Name, "The trade");
            Set(beat, ConversationPorts.Speaker, speaker);
            Set(beat, ConversationPorts.Line, BoonSwapChoices.Line);
            Set(beat, ConversationPorts.Width, BeatWidth.Default);
            beat.ApplyTitle();
            graph.Connect(start.GetOutputPortByName(ConversationPorts.Next), beat.GetInputPortByName(ConversationPorts.In));

            beat.CreateBlockNode<ChoiceNode>();
            var accept = beat.GetBlock(beat.BlockCount - 1) as ChoiceNode;
            Set(accept, ConversationPorts.Label, BoonSwapChoices.Accept);
            Set(accept, ConversationPorts.Reply, BoonSwapChoices.AcceptReply);

            var invoke = new InvokeNode { Position = new Vector2(980f, 80f) };
            graph.AddNode(invoke);
            var action = new UnityEvent();
            UnityEventTools.AddPersistentListener(action, service.Commit);
            Set(invoke, ConversationPorts.Invoke, action);
            graph.Connect(accept.GetOutputPortByName(ConversationPorts.Next), invoke.GetInputPortByName(ConversationPorts.In));

            beat.CreateBlockNode<ChoiceNode>();
            var leave = beat.GetBlock(beat.BlockCount - 1) as ChoiceNode;
            Set(leave, ConversationPorts.Label, BoonSwapChoices.Leave);
            Set(leave, ConversationPorts.Reply, BoonSwapChoices.LeaveReply);
        }

        private static void BuildNothing(ConversationGraph graph, Speaker speaker)
        {
            var start = new StartNode { Position = new Vector2(0f, 0f) };
            graph.AddNode(start);

            var beat = new BeatNode { Position = new Vector2(280f, 0f) };
            graph.AddNode(beat);
            Set(beat, ConversationPorts.Name, "Nothing to trade");
            Set(beat, ConversationPorts.Speaker, speaker);
            Set(beat, ConversationPorts.Line, BoonSwapChoices.NothingLine);
            Set(beat, ConversationPorts.Width, BeatWidth.Default);
            beat.ApplyTitle();
            graph.Connect(start.GetOutputPortByName(ConversationPorts.Next), beat.GetInputPortByName(ConversationPorts.In));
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
