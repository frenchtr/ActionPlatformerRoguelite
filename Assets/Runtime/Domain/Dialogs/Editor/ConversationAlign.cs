using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    /// <summary>
    /// Lines conversation nodes up in columns. Depth grows to the right and siblings stack
    /// downward, centered on their parent. Choice order is the sibling order.
    /// </summary>
    public static class ConversationAlign
    {
        public const float ColumnGap = 80f;

        public const float RowGap = 48f;

        public static Vector2 DefaultSize(Node node)
        {
            if (node is BeatNode beat)
            {
                var choices = Mathf.Max(1, ConversationGraphWalk.Choices(beat).Count);
                return new Vector2(BeatWidth.Read(beat), 140f + (72f * choices));
            }

            if (node is InvokeNode)
            {
                return new Vector2(InvokeNode.MinWidth, 200f);
            }

            return new Vector2(180f, 56f);
        }

        public static Dictionary<Node, Vector2> LayoutChildren(IReadOnlyList<Node> roots, Func<Node, Vector2> size)
        {
            var placed = new Dictionary<Node, Vector2>();
            var groups = new List<ChildGroup>();
            if (roots == null)
            {
                return placed;
            }

            foreach (var root in roots)
            {
                var anchor = Anchor(root);
                if (anchor == null)
                {
                    continue;
                }

                var group = FindGroup(groups, anchor);
                if (root is not ChoiceNode && group.Children.Count > 0)
                {
                    group.Children.Clear();
                }

                if (root is not ChoiceNode)
                {
                    group.Full = true;
                }

                if (group.Full)
                {
                    Replace(group.Children, Downstream(anchor));
                }
                else
                {
                    AddNew(group.Children, Downstream(root));
                }
            }

            var pending = new List<ChildGroup>(groups);
            while (pending.Count > 0)
            {
                var index = IndexOfReady(pending);
                var group = pending[index];
                pending.RemoveAt(index);
                StackChildren(group, groups, placed, size);
            }

            PlaceSharedChildren(groups, placed, size);
            return placed;
        }

        public static Dictionary<Node, Vector2> LayoutAll(IReadOnlyList<Node> roots, Func<Node, Vector2> size)
        {
            var placed = new Dictionary<Node, Vector2>();
            var flowRoots = FlowRoots(roots);
            if (flowRoots.Count == 0)
            {
                return placed;
            }

            var depthOf = new Dictionary<Node, int>();
            var pinned = new HashSet<Node>();
            foreach (var root in flowRoots)
            {
                pinned.Add(root.Anchor);
            }

            foreach (var root in flowRoots)
            {
                if (root.OnlyChild != null)
                {
                    if (!depthOf.ContainsKey(root.Anchor))
                    {
                        depthOf[root.Anchor] = 0;
                    }

                    Walk(root.OnlyChild, depthOf[root.Anchor] + 1, new HashSet<Node>(), depthOf, pinned);
                    continue;
                }

                Walk(root.Anchor, 0, new HashSet<Node>(), depthOf, pinned);
            }

            if (depthOf.Count == 0)
            {
                return placed;
            }

            var infos = new Dictionary<Node, LayoutNode>(depthOf.Count);
            var maxDepth = 0;
            foreach (var pair in depthOf)
            {
                maxDepth = Mathf.Max(maxDepth, pair.Value);
                infos.Add(pair.Key, new LayoutNode
                {
                    Node = pair.Key,
                    Depth = pair.Value,
                    Size = SizeOf(pair.Key, size),
                });
            }

            var layers = new List<LayoutNode>[maxDepth + 1];
            for (var depth = 0; depth <= maxDepth; depth++)
            {
                layers[depth] = new List<LayoutNode>();
            }

            foreach (var info in infos.Values)
            {
                layers[info.Depth].Add(info);
            }

            foreach (var info in infos.Values)
            {
                foreach (var child in Downstream(info.Node))
                {
                    if (child == info.Node || !infos.TryGetValue(child, out var childInfo))
                    {
                        continue;
                    }

                    childInfo.Parents.Add(info);
                }
            }

            foreach (var info in infos.Values)
            {
                foreach (var child in Downstream(info.Node))
                {
                    if (child == info.Node || !infos.TryGetValue(child, out var childInfo))
                    {
                        continue;
                    }

                    if (childInfo.Parents.Count == 1
                        && childInfo.Depth == info.Depth + 1)
                    {
                        info.Children.Add(childInfo);
                    }
                }
            }

            for (var depth = maxDepth; depth >= 0; depth--)
            {
                foreach (var info in layers[depth])
                {
                    info.Subtree = info.Size.y;
                    if (info.Children.Count == 0)
                    {
                        continue;
                    }

                    var stack = RowGap * (info.Children.Count - 1);
                    foreach (var child in info.Children)
                    {
                        stack += child.Subtree;
                    }

                    info.Subtree = Mathf.Max(info.Size.y, stack);
                }
            }

            var layerRight = float.NegativeInfinity;
            foreach (var info in layers[0])
            {
                info.X = info.Node.Position.x;
                info.Y = info.Node.Position.y;
                info.Placed = true;
                layerRight = Mathf.Max(layerRight, info.X + info.Size.x);
            }

            for (var depth = 1; depth <= maxDepth; depth++)
            {
                var width = 1f;
                foreach (var info in layers[depth])
                {
                    width = Mathf.Max(width, info.Size.x);
                }

                var x = layerRight + ColumnGap;
                foreach (var info in layers[depth])
                {
                    info.X = x;
                }

                layerRight = x + width;
            }

            for (var depth = 0; depth <= maxDepth; depth++)
            {
                if (depth > 0)
                {
                    foreach (var info in layers[depth])
                    {
                        if (!info.Placed)
                        {
                            PlaceByParents(info);
                            info.Placed = true;
                        }
                    }

                    Separate(layers[depth]);
                }

                foreach (var info in layers[depth])
                {
                    PlaceChildren(info);
                }
            }

            foreach (var info in infos.Values)
            {
                placed[info.Node] = new Vector2(info.X, info.Y);
            }

            return placed;
        }

        public static void Apply(Graph graph, IReadOnlyDictionary<Node, Vector2> positions, string undoName)
        {
            if (graph == null || positions == null || positions.Count == 0)
            {
                return;
            }

            var changed = false;
            foreach (var pair in positions)
            {
                if (pair.Key == null || pair.Key is BlockNode || pair.Key.Graph != graph)
                {
                    continue;
                }

                if ((pair.Key.Position - pair.Value).sqrMagnitude > 0.25f)
                {
                    changed = true;
                    break;
                }
            }

            if (!changed)
            {
                return;
            }

            graph.UndoBeginRecordGraph(string.IsNullOrEmpty(undoName) ? "Align" : undoName);
            try
            {
                foreach (var pair in positions)
                {
                    if (pair.Key == null || pair.Key is BlockNode || pair.Key.Graph != graph)
                    {
                        continue;
                    }

                    pair.Key.Position = pair.Value;
                }

                MarkDirty(graph);
            }
            finally
            {
                graph.UndoEndRecordGraph();
            }
        }

        public static void Align(
            ConversationGraph graph,
            IReadOnlyList<Node> roots,
            bool all,
            Func<Node, Vector2> size,
            string undoName)
        {
            var positions = all ? LayoutAll(roots, size) : LayoutChildren(roots, size);
            Apply(graph, positions, undoName);
        }

        private static void StackChildren(
            ChildGroup group,
            List<ChildGroup> groups,
            Dictionary<Node, Vector2> placed,
            Func<Node, Vector2> size)
        {
            var stacked = new List<Node>();
            foreach (var child in group.Children)
            {
                if (ParentCount(groups, child) == 1)
                {
                    stacked.Add(child);
                }
            }

            if (stacked.Count == 0)
            {
                return;
            }

            var anchorPos = PositionOf(placed, group.Anchor);
            var anchorSize = SizeOf(group.Anchor, size);
            var stack = RowGap * (stacked.Count - 1);
            foreach (var child in stacked)
            {
                stack += SizeOf(child, size).y;
            }

            var cursor = anchorPos.y + (anchorSize.y * 0.5f) - (stack * 0.5f);
            var x = anchorPos.x + anchorSize.x + ColumnGap;
            foreach (var child in stacked)
            {
                var height = SizeOf(child, size).y;
                placed[child] = new Vector2(x, cursor);
                cursor += height + RowGap;
            }
        }

        private static void PlaceSharedChildren(
            List<ChildGroup> groups,
            Dictionary<Node, Vector2> placed,
            Func<Node, Vector2> size)
        {
            var shared = new List<Node>();
            foreach (var group in groups)
            {
                foreach (var child in group.Children)
                {
                    if (ParentCount(groups, child) > 1 && !shared.Contains(child))
                    {
                        shared.Add(child);
                    }
                }
            }

            foreach (var child in shared)
            {
                var minY = float.PositiveInfinity;
                var maxY = float.NegativeInfinity;
                var right = float.NegativeInfinity;
                foreach (var group in groups)
                {
                    if (!group.Children.Contains(child))
                    {
                        continue;
                    }

                    var pos = PositionOf(placed, group.Anchor);
                    var anchorSize = SizeOf(group.Anchor, size);
                    minY = Mathf.Min(minY, pos.y);
                    maxY = Mathf.Max(maxY, pos.y + anchorSize.y);
                    right = Mathf.Max(right, pos.x + anchorSize.x);
                }

                var height = SizeOf(child, size).y;
                placed[child] = new Vector2(right + ColumnGap, ((minY + maxY) * 0.5f) - (height * 0.5f));
            }
        }

        private static void PlaceChildren(LayoutNode parent)
        {
            if (parent.Children.Count == 0)
            {
                return;
            }

            var stack = RowGap * (parent.Children.Count - 1);
            foreach (var child in parent.Children)
            {
                stack += child.Subtree;
            }

            var cursor = parent.Y + (parent.Size.y * 0.5f) - (stack * 0.5f);
            foreach (var child in parent.Children)
            {
                child.Y = cursor + ((child.Subtree - child.Size.y) * 0.5f);
                child.Placed = true;
                cursor += child.Subtree + RowGap;
            }
        }

        private static void PlaceByParents(LayoutNode node)
        {
            var minY = float.PositiveInfinity;
            var maxY = float.NegativeInfinity;
            var any = false;
            foreach (var parent in node.Parents)
            {
                if (!parent.Placed)
                {
                    continue;
                }

                any = true;
                minY = Mathf.Min(minY, parent.Y);
                maxY = Mathf.Max(maxY, parent.Y + parent.Size.y);
            }

            node.Y = any
                ? ((minY + maxY) * 0.5f) - (node.Size.y * 0.5f)
                : node.Node.Position.y;
        }

        private static void Separate(List<LayoutNode> nodes)
        {
            nodes.Sort((a, b) => a.Y.CompareTo(b.Y));
            var bottom = float.NegativeInfinity;
            foreach (var node in nodes)
            {
                var minY = bottom + RowGap;
                if (node.Y < minY)
                {
                    node.Y = minY;
                }

                bottom = node.Y + node.Size.y;
            }
        }

        private static void Walk(
            Node node,
            int depth,
            HashSet<Node> path,
            Dictionary<Node, int> depthOf,
            HashSet<Node> pinned)
        {
            if (!IsPlaceable(node) || !path.Add(node))
            {
                return;
            }

            if (depth > 0 && pinned.Contains(node))
            {
                path.Remove(node);
                return;
            }

            if (depthOf.TryGetValue(node, out var existing) && existing >= depth)
            {
                path.Remove(node);
                return;
            }

            depthOf[node] = depth;
            foreach (var child in Downstream(node))
            {
                Walk(child, depth + 1, path, depthOf, pinned);
            }

            path.Remove(node);
        }

        private static List<FlowRoot> FlowRoots(IReadOnlyList<Node> roots)
        {
            var list = new List<FlowRoot>();
            if (roots == null)
            {
                return list;
            }

            foreach (var root in roots)
            {
                if (root is ChoiceNode choice && choice.ContextNode is Node beat && IsPlaceable(beat))
                {
                    var next = Downstream(choice);
                    list.Add(new FlowRoot(beat, next.Count > 0 ? next[0] : null));
                    continue;
                }

                if (IsPlaceable(root))
                {
                    list.Add(new FlowRoot(root, null));
                }
            }

            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].OnlyChild == null)
                {
                    continue;
                }

                for (var j = 0; j < list.Count; j++)
                {
                    if (list[j].OnlyChild == null && list[j].Anchor == list[i].Anchor)
                    {
                        list.RemoveAt(i);
                        i--;
                        break;
                    }
                }
            }

            for (var i = 0; i < list.Count; i++)
            {
                for (var j = 0; j < list.Count; j++)
                {
                    if (i != j && Reaches(list[j], list[i].Anchor))
                    {
                        list.RemoveAt(i);
                        i--;
                        break;
                    }
                }
            }

            return list;
        }

        private static bool Reaches(FlowRoot root, Node target)
        {
            if (target == null || target == root.Anchor)
            {
                return false;
            }

            var seen = new HashSet<Node>();
            var stack = new Stack<Node>();
            if (root.OnlyChild != null)
            {
                stack.Push(root.OnlyChild);
            }
            else
            {
                foreach (var child in Downstream(root.Anchor))
                {
                    stack.Push(child);
                }
            }

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (node == target)
                {
                    return true;
                }

                if (!seen.Add(node))
                {
                    continue;
                }

                foreach (var child in Downstream(node))
                {
                    stack.Push(child);
                }
            }

            return false;
        }

        private static ChildGroup FindGroup(List<ChildGroup> groups, Node anchor)
        {
            foreach (var group in groups)
            {
                if (group.Anchor == anchor)
                {
                    return group;
                }
            }

            var created = new ChildGroup { Anchor = anchor };
            groups.Add(created);
            return created;
        }

        private static int IndexOfReady(List<ChildGroup> pending)
        {
            for (var i = 0; i < pending.Count; i++)
            {
                var waiting = false;
                foreach (var other in pending)
                {
                    if (other != pending[i] && other.Children.Contains(pending[i].Anchor))
                    {
                        waiting = true;
                        break;
                    }
                }

                if (!waiting)
                {
                    return i;
                }
            }

            return 0;
        }

        private static int ParentCount(List<ChildGroup> groups, Node child)
        {
            var count = 0;
            foreach (var group in groups)
            {
                if (group.Children.Contains(child))
                {
                    count++;
                }
            }

            return count;
        }

        private static Vector2 PositionOf(Dictionary<Node, Vector2> placed, Node node)
        {
            return placed.TryGetValue(node, out var position) ? position : node.Position;
        }

        private static Node Anchor(Node node)
        {
            if (node is ChoiceNode choice && choice.ContextNode is Node beat && IsPlaceable(beat))
            {
                return beat;
            }

            return IsPlaceable(node) ? node : null;
        }

        private static List<Node> Downstream(Node node)
        {
            var next = new List<Node>();
            if (node is ChoiceNode choice)
            {
                Add(next, ConversationGraphWalk.Next(choice));
                return next;
            }

            if (node is BeatNode beat)
            {
                var choices = ConversationGraphWalk.Choices(beat);
                if (choices.Count == 0)
                {
                    Add(next, ConversationGraphWalk.Next(beat));
                    return next;
                }

                foreach (var block in choices)
                {
                    Add(next, ConversationGraphWalk.Next(block));
                }

                Add(next, ConversationGraphWalk.Next(beat));
                return next;
            }

            Add(next, ConversationGraphWalk.Next(node));
            return next;
        }

        private static void Add(List<Node> next, INode candidate)
        {
            if (candidate is Node node && IsPlaceable(node) && !next.Contains(node))
            {
                next.Add(node);
            }
        }

        private static void AddNew(List<Node> target, List<Node> source)
        {
            foreach (var node in source)
            {
                if (!target.Contains(node))
                {
                    target.Add(node);
                }
            }
        }

        private static void Replace(List<Node> target, List<Node> source)
        {
            target.Clear();
            target.AddRange(source);
        }

        private static bool IsPlaceable(Node node)
        {
            return node is StartNode or BeatNode or InvokeNode;
        }

        private static Vector2 SizeOf(Node node, Func<Node, Vector2> size)
        {
            var value = size != null ? size(node) : DefaultSize(node);
            if (float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.x) || float.IsInfinity(value.y)
                || value.x < 1f || value.y < 1f)
            {
                return DefaultSize(node);
            }

            return value;
        }

        private static void MarkDirty(Graph graph)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var implementation = graph.GetType().GetField("m_Implementation", flags)?.GetValue(graph);
            if (implementation?.GetType().GetProperty("GraphObject", flags)?.GetValue(implementation) is UnityEngine.Object graphObject)
            {
                EditorUtility.SetDirty(graphObject);
            }
        }

        private sealed class ChildGroup
        {
            public Node Anchor;
            public bool Full;
            public readonly List<Node> Children = new();
        }

        private readonly struct FlowRoot
        {
            public FlowRoot(Node anchor, Node onlyChild)
            {
                this.Anchor = anchor;
                this.OnlyChild = onlyChild;
            }

            public Node Anchor { get; }

            public Node OnlyChild { get; }
        }

        private sealed class LayoutNode
        {
            public Node Node;
            public Vector2 Size;
            public int Depth;
            public float X;
            public float Y;
            public float Subtree;
            public bool Placed;
            public readonly List<LayoutNode> Parents = new();
            public readonly List<LayoutNode> Children = new();
        }
    }
}
