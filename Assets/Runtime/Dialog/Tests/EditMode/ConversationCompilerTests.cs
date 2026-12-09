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
            AssertInvoke(asset, beat.ChoiceIndices[0], "GrantWeaponUpgrade");
            AssertInvoke(asset, beat.ChoiceIndices[1], "GrantSustain");
            AssertInvoke(asset, beat.ChoiceIndices[2], "GrantAbilityUpgrade");
        }

        [Test]
        public void BeatWidth_ClampsToTheDragRange()
        {
            Assert.That(BeatWidth.Clamp(0f), Is.EqualTo(BeatWidth.Default));
            Assert.That(BeatWidth.Clamp(float.NaN), Is.EqualTo(BeatWidth.Default));
            Assert.That(BeatWidth.Clamp(10f), Is.EqualTo(BeatWidth.Min));
            Assert.That(BeatWidth.Clamp(5000f), Is.EqualTo(BeatWidth.Max));
            Assert.That(BeatWidth.Clamp(640f), Is.EqualTo(640f));
        }

        [Test]
        public void Beat_StoresTheWidthOption()
        {
            var graph = CreateGraph();
            try
            {
                BeatNode beat = null;
                graph.UndoBeginRecordGraph("Test beat width");
                try
                {
                    beat = new BeatNode { Position = Vector2.zero };
                    graph.AddNode(beat);
                    Assert.That(BeatWidth.Read(beat), Is.EqualTo(BeatWidth.Default));
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }

                BeatWidth.Commit(beat, 640f);
                Assert.That(BeatWidth.Read(beat), Is.EqualTo(640f));
                BeatWidth.Commit(beat, 10f);
                Assert.That(BeatWidth.Read(beat), Is.EqualTo(BeatWidth.Min));
            }
            finally
            {
                DeleteTemp();
            }
        }

        private static void AssertChoice(ConversationAsset asset, int choiceIndex, string label)
        {
            Assert.That(asset.TryGetNode(choiceIndex, out var choice), Is.True);
            Assert.That(choice.Kind, Is.EqualTo(ConversationNodeKind.Choice));
            Assert.That(choice.Label, Is.EqualTo(label));
            Assert.That(asset.TryGetNode(choice.Next, out var invoke), Is.True);
            Assert.That(invoke.Kind, Is.EqualTo(ConversationNodeKind.Invoke));
            Assert.That(asset.TryGetNode(invoke.Next, out var end), Is.True);
            Assert.That(end.Kind, Is.EqualTo(ConversationNodeKind.End));
        }

        private static void AssertInvoke(ConversationAsset asset, int choiceIndex, string methodName)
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

            var invoke = new InvokeNode { Position = new Vector2(520f, y) };
            var end = new EndNode { Position = new Vector2(760f, y) };
            graph.AddNode(invoke);
            graph.AddNode(end);
            graph.Connect(choice.GetOutputPortByName(ConversationPorts.Next), invoke.GetInputPortByName(ConversationPorts.In));
            graph.Connect(invoke.GetOutputPortByName(ConversationPorts.Next), end.GetInputPortByName(ConversationPorts.In));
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
