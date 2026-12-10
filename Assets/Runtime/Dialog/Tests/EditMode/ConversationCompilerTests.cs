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
                    graph.AddNode(new BeatNode { Position = Vector2.zero });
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
        public void UnwiredChoice_EndsTheConversation()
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

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var compiled), Is.True);
                        Assert.That(asset.TryGetNode(compiled.ChoiceIndices[0], out var compiledChoice), Is.True);
                        Assert.That(compiledChoice.Next, Is.EqualTo(ConversationNode.None));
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
        public void Statement_ContinuesIntoTheNextBeat()
        {
            var graph = CreateGraph();
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    var start = new StartNode { Position = Vector2.zero };
                    var said = new BeatNode { Position = new Vector2(200f, 0f) };
                    var asked = new BeatNode { Position = new Vector2(480f, 0f) };
                    graph.AddNode(start);
                    graph.AddNode(said);
                    graph.AddNode(asked);
                    Set(said, ConversationPorts.Line, "The dark is hungry.");
                    Set(asked, ConversationPorts.Line, "What do you carry?");
                    asked.CreateBlockNode<ChoiceNode>();
                    Set(asked.GetBlock(0) as ChoiceNode, ConversationPorts.Label, "Nothing.");
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        said.GetInputPortByName(ConversationPorts.In));
                    graph.Connect(
                        said.GetOutputPortByName(ConversationPorts.Next),
                        asked.GetInputPortByName(ConversationPorts.In));

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var first), Is.True);
                        Assert.That(first.Line, Is.EqualTo("The dark is hungry."));
                        Assert.That(first.ChoiceIndices.Length, Is.EqualTo(0));
                        Assert.That(asset.TryGetNode(first.Next, out var second), Is.True);
                        Assert.That(second.Line, Is.EqualTo("What do you carry?"));
                        Assert.That(second.ChoiceIndices.Length, Is.EqualTo(1));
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
        public void Beat_KeepsItsNameOffTheSpokenLine()
        {
            var graph = CreateGraph();
            var speaker = ScriptableObject.CreateInstance<Speaker>();
            speaker.name = "Keeper";
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    var start = new StartNode { Position = Vector2.zero };
                    var beat = new BeatNode { Position = new Vector2(200f, 0f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    Set(beat, ConversationPorts.Name, "Final act");
                    Set(beat, ConversationPorts.Speaker, speaker);
                    Set(beat, ConversationPorts.Line, "Then perhaps my final act won't be another death.");
                    Set(beat, ConversationPorts.Verb, "He hands you the sealed letter.");
                    beat.ApplyTitle();
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        beat.GetInputPortByName(ConversationPorts.In));

                    Assert.That(beat.Title, Is.EqualTo("Final act"));
                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var compiled), Is.True);
                        Assert.That(compiled.Speaker, Is.SameAs(speaker));
                        Assert.That(compiled.Line, Is.EqualTo("Then perhaps my final act won't be another death."));
                        Assert.That(compiled.Verb, Is.EqualTo("He hands you the sealed letter."));
                        Assert.That(compiled.Line, Is.Not.EqualTo(beat.Title));
                        Assert.That(compiled.Verb, Is.Not.EqualTo(beat.Title));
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
                Object.DestroyImmediate(speaker);
                DeleteTemp();
            }
        }

        [Test]
        public void VerbOnlyBeat_Compiles()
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
                    Set(beat, ConversationPorts.Verb, "He hands you the sealed letter.");
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        beat.GetInputPortByName(ConversationPorts.In));

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var compiled), Is.True);
                        Assert.That(compiled.Line, Is.Empty);
                        Assert.That(compiled.Verb, Is.EqualTo("He hands you the sealed letter."));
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
        public void BeatWithoutLineOrVerb_DoesNotCompile()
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
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        beat.GetInputPortByName(ConversationPorts.In));

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.False);
                    Assert.That(asset, Is.Null);
                    Assert.That(error, Does.Contain("line or a verb"));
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
        public void KingsApology_ShowsTheLetterAsAVerbOnTheSpokenBeat()
        {
            const string path = "Assets/Runtime/Dialog/Conversations/The King's Apology.conversation";
            var graph = GraphDatabase.LoadGraph<ConversationGraph>(path);
            Assert.That(graph, Is.Not.Null);

            BeatNode spoken = null;
            var verbOnItsOwnBeat = false;
            foreach (var node in graph.GetNodes())
            {
                if (node is not BeatNode beat)
                {
                    continue;
                }

                var line = Option<string>(beat, ConversationPorts.Line);
                if (line == "He hands you the sealed letter.")
                {
                    verbOnItsOwnBeat = true;
                }

                if (line != "Then perhaps my final act won't be another death.")
                {
                    continue;
                }

                spoken = beat;
                Assert.That(Option<string>(beat, ConversationPorts.Verb), Is.EqualTo("He hands you the sealed letter."));
                var speaker = Option<Speaker>(beat, ConversationPorts.Speaker);
                Assert.That(speaker, Is.Not.Null);
                Assert.That(speaker.DisplayName, Is.EqualTo("Executioner"));
                Assert.That(
                    beat.GetOutputPortByName(ConversationPorts.Next).FirstConnectedPort.GetNode(),
                    Is.InstanceOf<InvokeNode>());
            }

            Assert.That(spoken, Is.Not.Null);
            Assert.That(verbOnItsOwnBeat, Is.False);
        }

        [Test]
        public void Invoke_DefaultWidthFitsAnObjectField()
        {
            Assert.That(ConversationAlign.DefaultSize(new InvokeNode()).x, Is.EqualTo(InvokeNode.MinWidth));
            Assert.That(InvokeNode.MinWidth, Is.GreaterThanOrEqualTo(640f));
        }

        [Test]
        public void BeatWithChoices_IgnoresItsOwnWire()
        {
            var graph = CreateGraph();
            try
            {
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    var start = new StartNode { Position = Vector2.zero };
                    var beat = new BeatNode { Position = new Vector2(200f, 0f) };
                    var aside = new BeatNode { Position = new Vector2(480f, 120f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    graph.AddNode(aside);
                    Set(beat, ConversationPorts.Line, "Choose.");
                    Set(aside, ConversationPorts.Line, "Ignored.");
                    beat.CreateBlockNode<ChoiceNode>();
                    Set(beat.GetBlock(0) as ChoiceNode, ConversationPorts.Label, "Stay.");
                    graph.Connect(
                        start.GetOutputPortByName(ConversationPorts.Next),
                        beat.GetInputPortByName(ConversationPorts.In));
                    graph.Connect(
                        beat.GetOutputPortByName(ConversationPorts.Next),
                        aside.GetInputPortByName(ConversationPorts.In));

                    Assert.That(ConversationCompiler.TryCompile(graph, out var asset, out var error), Is.True, error);
                    try
                    {
                        Assert.That(asset.NodeCount, Is.EqualTo(2));
                        Assert.That(asset.TryGetNode(asset.StartIndex, out var compiled), Is.True);
                        Assert.That(compiled.Next, Is.EqualTo(ConversationNode.None));
                        Assert.That(compiled.ChoiceIndices.Length, Is.EqualTo(1));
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
        public void Start_IsNotDeletable()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                graph.UndoBeginRecordGraph("Test conversation");
                try
                {
                    start = new StartNode { Position = Vector2.zero };
                    graph.AddNode(start);
                }
                finally
                {
                    graph.UndoEndRecordGraph();
                }

                Assert.That(ConversationStart.IsDeletable(start), Is.False);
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
            Assert.That(beat.Verb, Is.Empty);
            Assert.That(beat.Speaker, Is.Not.Null);
            Assert.That(beat.Speaker.DisplayName, Is.EqualTo("The Lantern Keeper"));
            Assert.That(beat.Speaker.Role, Is.EqualTo("One light left"));
            Assert.That(beat.ChoiceIndices.Length, Is.EqualTo(3));
            AssertInvoke(asset, beat.ChoiceIndices[0], "GrantWeaponUpgrade");
            AssertInvoke(asset, beat.ChoiceIndices[1], "GrantSustain");
            AssertInvoke(asset, beat.ChoiceIndices[2], "GrantAbilityUpgrade");
            Assert.That(
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long fileId),
                Is.True);
            Assert.That(guid, Is.EqualTo("67c8cec89405024a09048b3a25f58089"));
            Assert.That(fileId, Is.EqualTo(7194093555672020370L));
        }

        [Test]
        public void Minimap_MapsADragToTheGraphAndCentersIt()
        {
            var graph = new Rect(0f, 0f, 1000f, 500f);
            var minimap = new Rect(10f, 20f, 100f, 50f);
            Assert.That(ConversationMinimap.TryGraphPoint(graph, minimap, new Vector2(60f, 45f), out var point), Is.True);
            Assert.That(point.x, Is.EqualTo(500f).Within(0.01f));
            Assert.That(point.y, Is.EqualTo(250f).Within(0.01f));

            var pan = ConversationMinimap.PanToCenter(new Vector2(800f, 600f), new Vector3(2f, 2f, 1f), point);
            Assert.That(pan.x, Is.EqualTo(-600f).Within(0.01f));
            Assert.That(pan.y, Is.EqualTo(-200f).Within(0.01f));
            Assert.That(ConversationMinimap.TryGraphPoint(graph, new Rect(0f, 0f, 0f, 10f), Vector2.zero, out _), Is.False);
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

        private static T Option<T>(Node node, string optionName)
        {
            var option = node.GetNodeOptionByName(optionName);
            Assert.That(option, Is.Not.Null, optionName);
            Assert.That(option.TryGetValue(out T value), Is.True, optionName);
            return value;
        }

        private static void AssertChoice(ConversationAsset asset, int choiceIndex, string label)
        {
            Assert.That(asset.TryGetNode(choiceIndex, out var choice), Is.True);
            Assert.That(choice.Kind, Is.EqualTo(ConversationNodeKind.Choice));
            Assert.That(choice.Label, Is.EqualTo(label));
            Assert.That(asset.TryGetNode(choice.Next, out var invoke), Is.True);
            Assert.That(invoke.Kind, Is.EqualTo(ConversationNodeKind.Invoke));
            Assert.That(invoke.Next, Is.EqualTo(ConversationNode.None));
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
            graph.AddNode(invoke);
            graph.Connect(choice.GetOutputPortByName(ConversationPorts.Next), invoke.GetInputPortByName(ConversationPorts.In));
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
