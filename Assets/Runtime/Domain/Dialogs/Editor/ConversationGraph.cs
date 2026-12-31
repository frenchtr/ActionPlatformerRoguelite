using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Dialogs
{
    [Graph(AssetExtension)]
    [Serializable]
    public sealed class ConversationGraph : Graph
    {
        public const string AssetExtension = "conversation";

        [MenuItem("Assets/Create/Dialog/Conversation")]
        private static void Create()
        {
            GraphDatabase.PromptInProjectBrowserToCreateNewAsset<ConversationGraph>();
        }

        public override bool IsConnectionAllowed(IPort output, IPort input)
        {
            if (output == null || input == null)
            {
                return false;
            }

            var from = output.GetNode();
            var to = input.GetNode();
            var allowed = from switch
            {
                StartNode => to is BeatNode,
                BeatNode => to is BeatNode or InvokeNode,
                ChoiceNode => to is BeatNode or InvokeNode,
                InvokeNode => to is BeatNode or InvokeNode,
                _ => false,
            };

            return allowed && base.IsConnectionAllowed(output, input);
        }

        public override void OnGraphChanged(GraphLogger logger)
        {
            var starts = new List<StartNode>();
            var all = new List<Node>();
            foreach (var node in this.GetNodes())
            {
                if (node is not Node model)
                {
                    continue;
                }

                all.Add(model);
                if (model is StartNode start)
                {
                    starts.Add(start);
                }
            }

            if (starts.Count == 0)
            {
                logger.LogError("A conversation needs one Start node.");
            }
            else if (starts.Count > 1)
            {
                for (var i = 0; i < starts.Count; i++)
                {
                    logger.LogError("A conversation can have only one Start node.", starts[i]);
                }
            }

            StartNode entry = starts.Count == 1 ? starts[0] : null;
            if (entry != null)
            {
                var first = ConversationGraphWalk.Next(entry);
                if (first is not BeatNode)
                {
                    logger.LogError("Start must connect to a Beat.", entry);
                }
            }

            var reachable = new HashSet<Hash128>();
            if (entry != null)
            {
                Mark(entry, reachable);
            }

            for (var i = 0; i < all.Count; i++)
            {
                var node = all[i];
                if (node is BeatNode beat)
                {
                    beat.ApplyTitle();
                    this.ValidateBeat(logger, beat);
                }
                else if (node is InvokeNode invoke)
                {
                    this.ValidateInvoke(logger, invoke);
                }

                if (entry != null && !reachable.Contains(node.ID) && node is not ChoiceNode)
                {
                    logger.LogWarning("This node cannot be reached from Start.", node);
                }
            }
        }

        private void ValidateBeat(GraphLogger logger, BeatNode beat)
        {
            if (string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(beat, ConversationPorts.Line))
                && string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(beat, ConversationPorts.Verb)))
            {
                logger.LogError("A beat needs a line or a verb.", beat);
            }

            var choices = 0;
            foreach (var block in beat.BlockNodes)
            {
                if (block is not ChoiceNode choice)
                {
                    logger.LogError("A beat only holds Choice blocks.", beat);
                    continue;
                }

                choices++;
                if (string.IsNullOrWhiteSpace(ConversationGraphWalk.Text(choice, ConversationPorts.Label)))
                {
                    logger.LogError("A choice needs a label.", choice);
                }

                var next = ConversationGraphWalk.Next(choice);
                if (next != null && next is not (BeatNode or InvokeNode))
                {
                    logger.LogError("A choice must connect to a Beat or an Invoke.", choice);
                }
            }

            if (choices > 3)
            {
                logger.LogError("A beat needs at most three choices.", beat);
            }

            var continuation = ConversationGraphWalk.Next(beat);
            if (continuation != null && continuation is not (BeatNode or InvokeNode))
            {
                logger.LogError("A beat must connect to a Beat or an Invoke.", beat);
            }
            else if (choices > 0 && continuation != null)
            {
                logger.LogWarning("A beat with choices leaves through those choices.", beat);
            }
        }

        private void ValidateInvoke(GraphLogger logger, InvokeNode invoke)
        {
            var next = ConversationGraphWalk.Next(invoke);
            if (next != null && next is not (BeatNode or InvokeNode))
            {
                logger.LogError("An Invoke must connect to a Beat or an Invoke.", invoke);
            }

            if (!ConversationGraphWalk.TryGet(invoke, ConversationPorts.Invoke, out UnityEvent action)
                || action == null
                || action.GetPersistentEventCount() == 0)
            {
                logger.LogWarning("This Invoke has no listeners.", invoke);
            }
        }

        private static void Mark(Node node, HashSet<Hash128> reachable)
        {
            if (node == null || !reachable.Add(node.ID))
            {
                return;
            }

            if (node is BeatNode beat)
            {
                foreach (var block in beat.BlockNodes)
                {
                    if (block is not ChoiceNode choice)
                    {
                        continue;
                    }

                    reachable.Add(choice.ID);
                    if (ConversationGraphWalk.Next(choice) is Node next)
                    {
                        Mark(next, reachable);
                    }
                }

                if (ConversationGraphWalk.Next(beat) is Node continuation)
                {
                    Mark(continuation, reachable);
                }

                return;
            }

            if (node is StartNode or InvokeNode)
            {
                if (ConversationGraphWalk.Next(node) is Node next)
                {
                    Mark(next, reachable);
                }
            }
        }
    }
}
