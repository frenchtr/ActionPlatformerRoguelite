using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using Unity.GraphToolkit.Editor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialog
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

                if (choices.Count != blocks || choices.Count < 1 || choices.Count > 3)
                {
                    error = "A beat needs one to three choices.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(beat, ConversationPorts.Line)))
                {
                    error = "A beat needs a line.";
                    return false;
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

                    if (ConversationGraphWalk.Next(choice) is not Node next)
                    {
                        error = "A choice must connect to a Beat, an Effect, or an End.";
                        return false;
                    }

                    if (!Include(next, ordered, seen, out error))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (node is EffectNode effect)
            {
                if (ConversationGraphWalk.Next(effect) is not Node next)
                {
                    error = "An effect must connect to a Beat, an Effect, or an End.";
                    return false;
                }

                return Include(next, ordered, seen, out error);
            }

            if (node is EndNode)
            {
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

                    record = ConversationNode.Beat(
                        beat.ID,
                        ConversationGraphWalk.Text(beat, ConversationPorts.Speaker),
                        ConversationGraphWalk.Text(beat, ConversationPorts.Line),
                        indices);
                    return true;

                case ChoiceNode choice:
                    if (ConversationGraphWalk.Next(choice) is not Node next || !indexOf.TryGetValue(next.ID, out var choiceNext))
                    {
                        error = "A choice must connect to a Beat, an Effect, or an End.";
                        return false;
                    }

                    record = ConversationNode.Choice(
                        choice.ID,
                        ConversationGraphWalk.Text(choice, ConversationPorts.Label),
                        ConversationGraphWalk.Text(choice, ConversationPorts.Reply),
                        choiceNext);
                    return true;

                case EffectNode effect:
                    if (ConversationGraphWalk.Next(effect) is not Node effectNext
                        || !indexOf.TryGetValue(effectNext.ID, out var effectIndex))
                    {
                        error = "An effect must connect to a Beat, an Effect, or an End.";
                        return false;
                    }

                    ConversationGraphWalk.TryGet(effect, ConversationPorts.Kind, out OfferingKind kind);
                    ConversationGraphWalk.TryGet(effect, ConversationPorts.Offering, out ScriptableObject offering);
                    if (offering != null && offering is not IOffering)
                    {
                        error = "Specific offering must be an offering asset.";
                        return false;
                    }

                    record = ConversationNode.Effect(effect.ID, kind, offering, effectIndex);
                    return true;

                case EndNode end:
                    record = ConversationNode.End(end.ID);
                    return true;

                default:
                    error = "A conversation wire landed on a node the player cannot walk.";
                    return false;
            }
        }
    }
}
