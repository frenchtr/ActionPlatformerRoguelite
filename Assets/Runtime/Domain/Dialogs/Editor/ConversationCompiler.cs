using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    public static class ConversationCompiler
    {
        public static bool TryCompile(ConversationGraph graph, out ConversationAsset asset, out string error)
        {
            asset = null;
            error = null;
            if (graph == null)
            {
                error = "Conversation graph is missing.";
                return false;
            }

            var created = ScriptableObject.CreateInstance<ConversationAsset>();
            if (!TryFill(graph, created, out error))
            {
                Object.DestroyImmediate(created);
                return false;
            }

            asset = created;
            return true;
        }

        private static bool TryFill(ConversationGraph graph, ConversationAsset asset, out string error)
        {
            error = null;
            StartNode start = null;
            var starts = 0;
            foreach (var node in graph.GetNodes())
            {
                if (node is not StartNode candidate)
                {
                    continue;
                }

                starts++;
                start = candidate;
            }

            if (starts != 1)
            {
                error = "A conversation needs one Start node.";
                return false;
            }

            if (ConversationGraphWalk.Next(start) is not BeatNode entry)
            {
                error = "Start must connect to a Beat.";
                return false;
            }

            var ordered = new List<Node>();
            var seen = new HashSet<Hash128>();
            if (!Include(entry, ordered, seen, out error))
            {
                return false;
            }

            var indexOf = new Dictionary<Hash128, int>(ordered.Count);
            for (var i = 0; i < ordered.Count; i++)
            {
                indexOf[ordered[i].ID] = i;
            }

            var records = new ConversationNode[ordered.Count];
            for (var i = 0; i < ordered.Count; i++)
            {
                if (!TryRecord(ordered[i], indexOf, out records[i], out error))
                {
                    return false;
                }
            }

            asset.SetCompiled(graph.ID, indexOf[entry.ID], records);
            return true;
        }

        private static bool Include(Node node, List<Node> ordered, HashSet<Hash128> seen, out string error)
        {
            error = null;
            if (node == null || !seen.Add(node.ID))
            {
                return true;
            }

            ordered.Add(node);
            if (node is BeatNode beat)
            {
                var choices = ConversationGraphWalk.Choices(beat);
                var blocks = 0;
                foreach (var block in beat.BlockNodes)
                {
                    blocks++;
                    if (block is not ChoiceNode)
                    {
                        error = "A beat only holds Choice blocks.";
                        return false;
                    }
                }

                if (choices.Count != blocks || choices.Count > 3)
                {
                    error = "A beat needs at most three choices.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(beat, ConversationPorts.Line))
                    && string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(beat, ConversationPorts.Verb)))
                {
                    error = "A beat needs a line or a verb.";
                    return false;
                }

                if (choices.Count == 0)
                {
                    if (ConversationGraphWalk.Next(beat) is Node continuation)
                    {
                        return Include(continuation, ordered, seen, out error);
                    }

                    return true;
                }

                for (var i = 0; i < choices.Count; i++)
                {
                    var choice = choices[i];
                    if (!seen.Add(choice.ID))
                    {
                        continue;
                    }

                    ordered.Add(choice);
                    if (string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(choice, ConversationPorts.Label)))
                    {
                        error = "A choice needs a label.";
                        return false;
                    }

                    if (ConversationGraphWalk.Next(choice) is Node next
                        && !Include(next, ordered, seen, out error))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (node is InvokeNode invoke)
            {
                if (ConversationGraphWalk.Next(invoke) is Node next)
                {
                    return Include(next, ordered, seen, out error);
                }

                return true;
            }

            error = "A conversation wire landed on a node the player cannot walk.";
            return false;
        }

        private static bool TryRecord(
            Node node,
            Dictionary<Hash128, int> indexOf,
            out ConversationNode record,
            out string error)
        {
            error = null;
            record = null;
            switch (node)
            {
                case BeatNode beat:
                    var choices = ConversationGraphWalk.Choices(beat);
                    var indices = new int[choices.Count];
                    for (var i = 0; i < choices.Count; i++)
                    {
                        indices[i] = indexOf[choices[i].ID];
                    }

                    var continuation = ConversationNode.None;
                    if (choices.Count == 0
                        && ConversationGraphWalk.Next(beat) is Node following
                        && indexOf.TryGetValue(following.ID, out var followingIndex))
                    {
                        continuation = followingIndex;
                    }

                    ConversationGraphWalk.TryGet(beat, ConversationPorts.Speaker, out Speaker speaker);
                    record = ConversationNode.Beat(
                        beat.ID,
                        speaker,
                        ConversationGraphWalk.Text(beat, ConversationPorts.Line),
                        ConversationGraphWalk.Text(beat, ConversationPorts.Verb),
                        indices,
                        continuation);
                    return true;

                case ChoiceNode choice:
                    if (!TryIndex(ConversationGraphWalk.Next(choice), indexOf, out var choiceNext, out error))
                    {
                        return false;
                    }

                    record = ConversationNode.Choice(
                        choice.ID,
                        ConversationGraphWalk.Text(choice, ConversationPorts.Label),
                        ConversationGraphWalk.Text(choice, ConversationPorts.Reply),
                        choiceNext);
                    return true;

                case InvokeNode invoke:
                    if (!TryIndex(ConversationGraphWalk.Next(invoke), indexOf, out var invokeIndex, out error))
                    {
                        return false;
                    }

                    ConversationGraphWalk.TryGet(invoke, ConversationPorts.Invoke, out UnityEvent action);
                    record = ConversationNode.Invoke(invoke.ID, CopyInvoke(action), invokeIndex);
                    return true;

                default:
                    error = "A conversation wire landed on a node the player cannot walk.";
                    return false;
            }
        }

        private static bool TryIndex(INode next, Dictionary<Hash128, int> indexOf, out int index, out string error)
        {
            index = ConversationNode.None;
            error = null;
            if (next == null)
            {
                return true;
            }

            if (next is Node node && indexOf.TryGetValue(node.ID, out index))
            {
                return true;
            }

            error = "A wire landed on a node the player cannot walk.";
            return false;
        }

        private static UnityEvent CopyInvoke(UnityEvent source)
        {
            if (source == null)
            {
                return new UnityEvent();
            }

            var clone = new UnityEvent();
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(source), clone);
            return clone;
        }
    }
}
