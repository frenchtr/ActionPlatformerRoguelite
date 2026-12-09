using System.IO;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Dialog
{
    public sealed class ConversationCompilerTests
    {
        private const string TempPath = "Assets/Runtime/Dialog/Tests/EditMode/TempConversation.conversation";

        [Test]
        public void LanternKeeperShape_CompilesTheThreeGrants()
        {
            var graph = CreateGraph();
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    BuildLantern(graph);
                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.StartIndex, Is.EqualTo(0));
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var beat), Is.True);
                        Assert.That(beat.Kind, Is.EqualTo(ConversationNodeKind.Beat));
                        Assert.That(beat.Line, Is.EqualTo(LanternKeeperChoices.Line));
                        Assert.That(beat.ChoiceIndices.Length, Is.EqualTo(3));

                        AssertChoice(asset, beat.ChoiceIndices[0], LanternKeeperChoices.Grudge);
                        AssertChoice(asset, beat.ChoiceIndices[1], LanternKeeperChoices.Wound);
                        AssertChoice(asset, beat.ChoiceIndices[2], LanternKeeperChoices.Nothing);
                    }
                    finally
                    {
                        Object.DestroyImmediate(asset);
                    }
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void MissingStart_DoesNotCompile()
        {
            var graph = CreateGraph();
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    graph.AddNode(new EndNode { Position = Vector2.zero });
                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.False);
                    Assert.That(asset, Is.Null);
                    Assert.That(error, Does.Contain("Start"));
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void UnwiredChoice_DoesNotCompile()
        {
            var graph = CreateGraph();
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    var start = new StartNode { Position = Vector2.zero };
                    var beat = new BeatNode { Position = new Vector2(200f, 0f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    beat.CreateBlockNode<ChoiceNode>();
                    var choice = beat.GetBlock(0) as ChoiceNode;
                    Set(beat, ConversationPorts.Line, "Line.");
                    Set(choice, ConversationPorts.Label, "Stay.");
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        beat.GetInputPortByName(ConversationPorts.In));

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out _), Is.False);
                    Assert.That(asset, Is.Null);
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void LanternKeeperAsset_ImportsTheThreeChoices()
        {
            var asset = LanternKeeperConversationBuilder.EnsureAsset();
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.TryGetNode(asset.StartIndex, out var beat), Is.True);
            Assert.That(beat.Line, Is.EqualTo(LanternKeeperChoices.Line));
            Assert.That(beat.ChoiceIndices.Length, Is.EqualTo(3));
            AssertCall(asset, beat.ChoiceIndices[0], "GrantWeaponUpgrade");
            AssertCall(asset, beat.ChoiceIndices[1], "GrantSustain");
            AssertCall(asset, beat.ChoiceIndices[2], "GrantAbilityUpgrade");
        }

        private static void AssertChoice(ConversationAsset asset, int choiceIndex, string label)
        {
            Assert.That(asset.TryGetNode(choiceIndex, out var choice), Is.True);
            Assert.That(choice.Kind, Is.EqualTo(ConversationNodeKind.Choice));
            Assert.That(choice.Label, Is.EqualTo(label));
            Assert.That(asset.TryGetNode(choice.Next, out var call), Is.True);
            Assert.That(call.Kind, Is.EqualTo(ConversationNodeKind.Call));
            Assert.That(asset.TryGetNode(call.Next, out var end), Is.True);
            Assert.That(end.Kind, Is.EqualTo(ConversationNodeKind.End));
        }

        private static void AssertCall(ConversationAsset asset, int choiceIndex, string methodName)
        {
            Assert.That(asset.TryGetNode(choiceIndex, out var choice), Is.True);
            Assert.That(asset.TryGetNode(choice.Next, out var call), Is.True);
            Assert.That(call.Action, Is.Not.Null);
            Assert.That(call.Action.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(call.Action.GetPersistentMethodName(0), Is.EqualTo(methodName));
            Assert.That(call.Action.GetPersistentTarget(0), Is.Not.Null);
        }

        private static void BuildLantern(ConversationGraph graph)
        {
            var start = new StartNode { Position = Vector2.zero };
            var beat = new BeatNode { Position = new Vector2(240f, 0f) };
            graph.AddNode(start);
            graph.AddNode(beat);
            Set(beat, ConversationPorts.Line, LanternKeeperChoices.Line);
            graph.Connect(
                start.GetOutputPortByName(ConversationPorts.Next),
                beat.GetInputPortByName(ConversationPorts.In));

            Link(graph, beat, LanternKeeperChoices.Grudge, LanternKeeperChoices.GrudgeReply, 160f);
            Link(graph, beat, LanternKeeperChoices.Wound, LanternKeeperChoices.WoundReply, 0f);
            Link(graph, beat, LanternKeeperChoices.Nothing, LanternKeeperChoices.NothingReply, -160f);
        }

        private static void Link(
            ConversationGraph graph,
            BeatNode beat,
            string label,
            string reply,
            float y)
        {
            beat.CreateBlockNode<ChoiceNode>();
            var choice = beat.GetBlock(beat.BlockCount - 1) as ChoiceNode;
            Set(choice, ConversationPorts.Label, label);
            Set(choice, ConversationPorts.Reply, reply);

            var call = new CallNode { Position = new Vector2(520f, y) };
            var end = new EndNode { Position = new Vector2(760f, y) };
            graph.AddNode(call);
            graph.AddNode(end);
            graph.Connect(choice.GetOutputPortByName(ConversationPorts.Next), call.GetInputPortByName(ConversationPorts.In));
            graph.Connect(call.GetOutputPortByName(ConversationPorts.Next), end.GetInputPortByName(ConversationPorts.In));
        }

        private static void Set<T>(Node node, string optionName, T value)
        {
            Assert.That(node.GetNodeOptionByName(optionName).TrySetValue(value), Is.True, optionName);
        }

        private static ConversationGraph CreateGraph()
        {
            DeleteTemp();
            return GraphDatabase.CreateGraph<ConversationGraph>(TempPath);
        }

        private static void DeleteTemp()
        {
            if (File.Exists(TempPath))
            {
                AssetDatabase.DeleteAsset(TempPath);
            }
        }
    }
}
