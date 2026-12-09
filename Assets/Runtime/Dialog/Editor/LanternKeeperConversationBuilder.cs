using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialog
{
    public static class LanternKeeperConversationBuilder
    {
        public const string AssetPath = "Assets/Runtime/Dialog/Conversations/LanternKeeper.conversation";

        public static ConversationAsset EnsureAsset()
        {
            var directory = Path.GetDirectoryName(AssetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            var graph = GraphDatabase.LoadGraph<ConversationGraph>(AssetPath)
                ?? GraphDatabase.CreateGraph<ConversationGraph>(AssetPath);
            if (IsEmpty(graph))
            {
                graph.UndoBeginRecordGraph("Build Lantern Keeper");
                try
                {
                    Build(graph);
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
            // Opening the scene unloads the imported asset. Load it again afterwards.
            var conversation = AssetDatabase.LoadAssetAtPath<ConversationAsset>(AssetPath);
            if (conversation == null || !EditorUtility.IsPersistent(conversation))
            {
                throw new System.InvalidOperationException(
                    "Lantern Keeper conversation did not import at " + AssetPath);
            }

            var npc = Object.FindAnyObjectByType<EventNpcInteractable>();
            if (npc == null)
            {
                throw new System.InvalidOperationException("EventNpcInteractable missing in Event.unity.");
            }

            var serialized = new SerializedObject(npc);
            var property = serialized.FindProperty("conversation");
            if (property == null)
            {
                throw new System.InvalidOperationException("Event NPC has no conversation property.");
            }

            property.objectReferenceValue = conversation;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (property.objectReferenceValue == null)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                    conversation,
                    out var guid,
                    out long localId);
                throw new System.InvalidOperationException(
                    "Unity rejected the conversation reference. guid "
                    + guid
                    + " localId "
                    + localId
                    + " path "
                    + AssetDatabase.GetAssetPath(conversation));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new System.InvalidOperationException("Failed to save Event.unity.");
            }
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

        private static void Build(ConversationGraph graph)
        {
            var start = new StartNode { Position = new Vector2(0f, 0f) };
            graph.AddNode(start);

            var beat = new BeatNode { Position = new Vector2(280f, 0f) };
            graph.AddNode(beat);
            Set(beat, ConversationPorts.Speaker, "Lantern Keeper");
            Set(beat, ConversationPorts.Line, LanternKeeperChoices.Line);
            graph.Connect(start.GetOutputPortByName(ConversationPorts.Next), beat.GetInputPortByName(ConversationPorts.In));

            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Grudge,
                LanternKeeperChoices.GrudgeReply,
                OfferingKind.WeaponUpgrade,
                new Vector2(680f, 180f));
            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Wound,
                LanternKeeperChoices.WoundReply,
                OfferingKind.Sustain,
                new Vector2(680f, 0f));
            LinkChoice(
                graph,
                beat,
                LanternKeeperChoices.Nothing,
                LanternKeeperChoices.NothingReply,
                OfferingKind.AbilityUpgrade,
                new Vector2(680f, -180f));
        }

        private static void LinkChoice(
            ConversationGraph graph,
            BeatNode beat,
            string label,
            string reply,
            OfferingKind kind,
            Vector2 effectPosition)
        {
            beat.CreateBlockNode<ChoiceNode>();
            var choice = beat.GetBlock(beat.BlockCount - 1) as ChoiceNode;
            Set(choice, ConversationPorts.Label, label);
            Set(choice, ConversationPorts.Reply, reply);

            var effect = new EffectNode { Position = effectPosition };
            graph.AddNode(effect);
            Set(effect, ConversationPorts.Kind, kind);

            var end = new EndNode { Position = effectPosition + new Vector2(280f, 0f) };
            graph.AddNode(end);

            graph.Connect(choice.GetOutputPortByName(ConversationPorts.Next), effect.GetInputPortByName(ConversationPorts.In));
            graph.Connect(effect.GetOutputPortByName(ConversationPorts.Next), end.GetInputPortByName(ConversationPorts.In));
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
