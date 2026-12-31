using System.IO;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Dialogs
{
    public sealed class ConversationAlignTests
    {
        private const string TempPath = "Assets/Runtime/Content/Dialogs/Tests/EditMode/TempAlign.conversation";

        [Test]
        public void Children_StackToTheRightInChoiceOrder()
        {
            var graph = CreateGraph();
            try
            {
                BeatNode beat = null;
                InvokeNode first = null;
                InvokeNode second = null;
                InvokeNode third = null;
                Edit(graph, () =>
                {
                    beat = new BeatNode { Position = Vector2.zero };
                    graph.AddNode(beat);
                    first = Target<InvokeNode>(graph, beat, new Vector2(20f, 400f));
                    second = Target<InvokeNode>(graph, beat, new Vector2(20f, 10f));
                    third = Target<InvokeNode>(graph, beat, new Vector2(20f, -200f));
                });

                var placed = ConversationAlign.LayoutChildren(new Node[] { beat }, Size);
                var height = 40f;
                var stack = (height * 3f) + (ConversationAlign.RowGap * 2f);
                var top = 50f - (stack * 0.5f);
                Assert.That(placed[first].x, Is.EqualTo(200f + ConversationAlign.ColumnGap).Within(0.01f));
                Assert.That(placed[first].y, Is.EqualTo(top).Within(0.01f));
                Assert.That(placed[second].y, Is.EqualTo(top + height + ConversationAlign.RowGap).Within(0.01f));
                Assert.That(placed[third].y, Is.EqualTo(top + ((height + ConversationAlign.RowGap) * 2f)).Within(0.01f));
                Assert.That(placed.ContainsKey(beat), Is.False);
                Assert.That(placed[first].y, Is.LessThan(placed[second].y));
                Assert.That(placed[second].y, Is.LessThan(placed[third].y));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void Children_OfAStatement_PlacesTheNextBeat()
        {
            var graph = CreateGraph();
            try
            {
                BeatNode said = null;
                BeatNode asked = null;
                Edit(graph, () =>
                {
                    said = new BeatNode { Position = Vector2.zero };
                    asked = new BeatNode { Position = new Vector2(900f, 900f) };
                    graph.AddNode(said);
                    graph.AddNode(asked);
                    Wire(graph, said, asked);
                });

                var placed = ConversationAlign.LayoutChildren(new Node[] { said }, Size);
                Assert.That(placed.Count, Is.EqualTo(1));
                Assert.That(placed[asked].x, Is.EqualTo(200f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[asked], new Vector2(200f, 100f), said.Position, new Vector2(200f, 100f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void Children_OfAChoice_MovesOnlyThatTarget()
        {
            var graph = CreateGraph();
            try
            {
                BeatNode beat = null;
                ChoiceNode chosen = null;
                InvokeNode kept = null;
                InvokeNode other = null;
                Edit(graph, () =>
                {
                    beat = new BeatNode { Position = new Vector2(10f, 30f) };
                    graph.AddNode(beat);
                    kept = Target<InvokeNode>(graph, beat, new Vector2(800f, 800f));
                    chosen = (ChoiceNode)beat.GetBlock(0);
                    other = Target<InvokeNode>(graph, beat, new Vector2(-100f, -100f));
                });

                var placed = ConversationAlign.LayoutChildren(new Node[] { chosen }, Size);
                Assert.That(placed.ContainsKey(kept), Is.True);
                Assert.That(placed.ContainsKey(other), Is.False);
                Assert.That(placed[kept].x, Is.EqualTo(10f + 200f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[kept], new Vector2(80f, 40f), beat.Position, new Vector2(200f, 100f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void Children_CenterASharedTargetBetweenParents()
        {
            var graph = CreateGraph();
            try
            {
                InvokeNode top = null;
                InvokeNode bottom = null;
                InvokeNode end = null;
                Edit(graph, () =>
                {
                    top = new InvokeNode { Position = new Vector2(0f, 0f) };
                    bottom = new InvokeNode { Position = new Vector2(0f, 200f) };
                    end = new InvokeNode { Position = new Vector2(900f, 900f) };
                    graph.AddNode(top);
                    graph.AddNode(bottom);
                    graph.AddNode(end);
                    Wire(graph, top, end);
                    Wire(graph, bottom, end);
                });

                var placed = ConversationAlign.LayoutChildren(new Node[] { top, bottom }, Size);
                Assert.That(placed.Count, Is.EqualTo(1));
                Assert.That(placed[end].x, Is.EqualTo(80f + ConversationAlign.ColumnGap).Within(0.01f));
                Assert.That(placed[end].y, Is.EqualTo(100f).Within(0.01f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void All_BuildsColumnsFromStart()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                BeatNode beat = null;
                InvokeNode invoke = null;
                InvokeNode end = null;
                Edit(graph, () =>
                {
                    start = new StartNode { Position = new Vector2(8f, 16f) };
                    beat = new BeatNode { Position = new Vector2(500f, 500f) };
                    invoke = new InvokeNode { Position = new Vector2(-40f, 90f) };
                    end = new InvokeNode { Position = new Vector2(10f, -10f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    graph.AddNode(invoke);
                    graph.AddNode(end);
                    Wire(graph, start, beat);
                    var choice = TargetExisting(graph, beat, invoke);
                    Wire(graph, invoke, end);
                    Assert.That(choice, Is.Not.Null);
                });

                var placed = ConversationAlign.LayoutAll(new Node[] { start }, Size);
                Assert.That(placed[start], Is.EqualTo(new Vector2(8f, 16f)));
                Assert.That(placed[beat].x, Is.EqualTo(8f + 100f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[beat], new Vector2(200f, 100f), start.Position, new Vector2(100f, 40f));
                Assert.That(placed[invoke].x, Is.EqualTo(placed[beat].x + 200f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[invoke], new Vector2(80f, 40f), placed[beat], new Vector2(200f, 100f));
                Assert.That(placed[end].x, Is.EqualTo(placed[invoke].x + 80f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[end], new Vector2(80f, 40f), placed[invoke], new Vector2(80f, 40f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void All_SharesAColumnAcrossBranches()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                InvokeNode invoke = null;
                InvokeNode side = null;
                InvokeNode after = null;
                Edit(graph, () =>
                {
                    start = new StartNode { Position = new Vector2(8f, 16f) };
                    var beat = new BeatNode { Position = new Vector2(1f, 1f) };
                    invoke = new InvokeNode { Position = Vector2.zero };
                    side = new InvokeNode { Position = Vector2.zero };
                    after = new InvokeNode { Position = Vector2.zero };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    graph.AddNode(invoke);
                    graph.AddNode(side);
                    graph.AddNode(after);
                    Wire(graph, start, beat);
                    TargetExisting(graph, beat, invoke);
                    TargetExisting(graph, beat, side);
                    Wire(graph, invoke, after);
                });

                var placed = ConversationAlign.LayoutAll(new Node[] { start }, Size);
                Assert.That(placed[side].x, Is.EqualTo(placed[invoke].x).Within(0.01f));
                Assert.That(placed[invoke].y, Is.LessThan(placed[side].y));
                Assert.That(placed[after].x, Is.EqualTo(placed[invoke].x + 80f + ConversationAlign.ColumnGap).Within(0.01f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void All_CentersAJoinOnItsParents()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                InvokeNode top = null;
                InvokeNode bottom = null;
                InvokeNode join = null;
                Edit(graph, () =>
                {
                    start = new StartNode { Position = new Vector2(0f, 0f) };
                    var beat = new BeatNode { Position = new Vector2(40f, 40f) };
                    top = new InvokeNode { Position = Vector2.zero };
                    bottom = new InvokeNode { Position = Vector2.zero };
                    join = new InvokeNode { Position = new Vector2(700f, 700f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    graph.AddNode(top);
                    graph.AddNode(bottom);
                    graph.AddNode(join);
                    Wire(graph, start, beat);
                    TargetExisting(graph, beat, top);
                    TargetExisting(graph, beat, bottom);
                    Wire(graph, top, join);
                    Wire(graph, bottom, join);
                });

                var placed = ConversationAlign.LayoutAll(new Node[] { start }, Size);
                Assert.That(placed[start], Is.EqualTo(Vector2.zero));
                Assert.That(placed[join].x, Is.EqualTo(placed[top].x + 80f + ConversationAlign.ColumnGap).Within(0.01f));
                var topMid = placed[top].y + 20f;
                var bottomMid = placed[bottom].y + 20f;
                Assert.That(placed[join].y + 20f, Is.EqualTo((topMid + bottomMid) * 0.5f).Within(0.01f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void All_StopsWhenAWireLoops()
        {
            var graph = CreateGraph();
            try
            {
                InvokeNode first = null;
                InvokeNode second = null;
                Edit(graph, () =>
                {
                    first = new InvokeNode { Position = new Vector2(12f, 24f) };
                    second = new InvokeNode { Position = new Vector2(300f, 300f) };
                    graph.AddNode(first);
                    graph.AddNode(second);
                    Wire(graph, first, second);
                    Wire(graph, second, first);
                    Assert.That(
                        second.GetOutputPortByName(ConversationPorts.Next).FirstConnectedPort?.GetNode(),
                        Is.SameAs(first));
                });

                var placed = ConversationAlign.LayoutAll(new Node[] { first }, Size);
                Assert.That(placed.Count, Is.EqualTo(2));
                Assert.That(placed[first], Is.EqualTo(new Vector2(12f, 24f)));
                Assert.That(placed[second].x, Is.EqualTo(12f + 80f + ConversationAlign.ColumnGap).Within(0.01f));
                AssertCentered(placed[second], new Vector2(80f, 40f), first.Position, new Vector2(80f, 40f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void All_LeavesUnreachableNodes()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                InvokeNode orphan = null;
                Edit(graph, () =>
                {
                    start = new StartNode { Position = Vector2.zero };
                    orphan = new InvokeNode { Position = new Vector2(40f, 50f) };
                    graph.AddNode(start);
                    graph.AddNode(orphan);
                });

                var placed = ConversationAlign.LayoutAll(new Node[] { start }, Size);
                Assert.That(placed.ContainsKey(start), Is.True);
                Assert.That(placed.ContainsKey(orphan), Is.False);
            }
            finally
            {
                DeleteTemp();
            }
        }

        [Test]
        public void Apply_MovesTheDownstreamNodes()
        {
            var graph = CreateGraph();
            try
            {
                StartNode start = null;
                BeatNode beat = null;
                InvokeNode orphan = null;
                Edit(graph, () =>
                {
                    start = new StartNode { Position = new Vector2(4f, 6f) };
                    beat = new BeatNode { Position = new Vector2(5000f, 5000f) };
                    orphan = new InvokeNode { Position = new Vector2(15f, 25f) };
                    graph.AddNode(start);
                    graph.AddNode(beat);
                    graph.AddNode(orphan);
                    Wire(graph, start, beat);
                    Target<InvokeNode>(graph, beat, new Vector2(9f, 9f));
                });

                var expected = ConversationAlign.LayoutAll(new Node[] { start }, Size);
                ConversationAlign.Apply(graph, expected, "Align All");
                Assert.That(beat.Position.x, Is.EqualTo(expected[beat].x).Within(0.01f));
                Assert.That(beat.Position.y, Is.EqualTo(expected[beat].y).Within(0.01f));
                Assert.That(orphan.Position, Is.EqualTo(new Vector2(15f, 25f)));
                ConversationAlign.Apply(graph, expected, "Align All");
                Assert.That(beat.Position.x, Is.EqualTo(expected[beat].x).Within(0.01f));
            }
            finally
            {
                DeleteTemp();
            }
        }

        private static void AssertCentered(Vector2 child, Vector2 childSize, Vector2 parent, Vector2 parentSize)
        {
            var childMid = child.y + (childSize.y * 0.5f);
            var parentMid = parent.y + (parentSize.y * 0.5f);
            Assert.That(childMid, Is.EqualTo(parentMid).Within(0.01f));
        }

        private static Vector2 Size(Node node)
        {
            return node switch
            {
                BeatNode => new Vector2(200f, 100f),
                InvokeNode => new Vector2(80f, 40f),
                _ => new Vector2(100f, 40f),
            };
        }

        private static T Target<T>(ConversationGraph graph, BeatNode beat, Vector2 position)
            where T : Node, new()
        {
            var node = new T { Position = position };
            graph.AddNode(node);
            TargetExisting(graph, beat, node);
            return node;
        }

        private static ChoiceNode TargetExisting(ConversationGraph graph, BeatNode beat, Node target)
        {
            beat.CreateBlockNode<ChoiceNode>();
            var choice = (ChoiceNode)beat.GetBlock(beat.BlockCount - 1);
            Wire(graph, choice, target);
            return choice;
        }

        private static void Wire(ConversationGraph graph, Node from, Node to)
        {
            graph.Connect(
                from.GetOutputPortByName(ConversationPorts.Next),
                to.GetInputPortByName(ConversationPorts.In));
        }

        private static void Edit(ConversationGraph graph, System.Action edit)
        {
            graph.UndoBeginRecordGraph("Test align");
            try
            {
                edit();
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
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
