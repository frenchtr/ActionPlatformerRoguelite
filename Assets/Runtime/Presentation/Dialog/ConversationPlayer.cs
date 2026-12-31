using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog
{
    /// <summary>
    /// Walks a <see cref="ConversationAsset"/> through the event dialog.
    /// An invoke runs its event and continues. A missing wire finishes the conversation.
    /// The caller decides what finishing means for the room.
    /// </summary>
    public sealed class ConversationPlayer
    {
        public const int StepCap = 64;

        public const string StepCapMessage = "[Conversation] Step cap reached.";

        private ConversationAsset conversation;
        private IConversationDialog dialog;
        private Action onFinished;
        private int[] pendingNext = Array.Empty<int>();
        private int steps;
        private bool running;
        private bool waiting;
        private bool finished;

        public bool IsRunning => this.running;

        public bool TryStart(
            ConversationAsset conversation,
            IConversationDialog dialog,
            Action onFinished)
        {
            if (this.running || conversation == null || dialog == null)
            {
                return false;
            }

            if (!conversation.TryGetNode(conversation.StartIndex, out _))
            {
                return false;
            }

            this.conversation = conversation;
            this.dialog = dialog;
            this.onFinished = onFinished;
            this.pendingNext = Array.Empty<int>();
            this.steps = 0;
            this.finished = false;
            this.waiting = false;
            this.running = true;
            this.Walk(conversation.StartIndex);
            return this.finished || this.waiting;
        }

        private void Walk(int index)
        {
            while (!this.finished && this.running && this.steps < StepCap)
            {
                if (index == ConversationNode.None)
                {
                    this.Finish();
                    return;
                }

                if (!this.conversation.TryGetNode(index, out var node))
                {
                    Debug.LogError("[Conversation] The next node is missing.");
                    this.running = false;
                    return;
                }

                this.steps++;
                switch (node.Kind)
                {
                    case ConversationNodeKind.Beat:
                        this.ShowBeat(node);
                        return;

                    case ConversationNodeKind.Invoke:
                        node.Action?.Invoke();
                        index = node.Next;
                        break;

                    case ConversationNodeKind.End:
                        this.Finish();
                        return;

                    default:
                        Debug.LogError("[Conversation] Landed on a choice. Choices are taken from a beat.");
                        this.running = false;
                        return;
                }
            }

            if (!this.finished && this.running)
            {
                Debug.LogError(StepCapMessage);
                this.Finish();
            }
        }

        private void ShowBeat(ConversationNode beat)
        {
            var indices = beat.ChoiceIndices;
            if (indices.Length == 0)
            {
                this.pendingNext = new[] { beat.Next };
                this.waiting = true;
                if (this.dialog.TryShow(
                    beat.Speaker,
                    beat.Line,
                    beat.Verb,
                    new[] { EventDialogPresenter.ContinueLabel },
                    new[] { string.Empty },
                    this.OnChosen))
                {
                    return;
                }

                this.waiting = false;
                this.pendingNext = Array.Empty<int>();
                this.running = false;
                Debug.LogWarning("[Conversation] The dialog did not open.");
                return;
            }

            if (indices.Length > EventDialogContent.MaxOptionCount)
            {
                Debug.LogError("[Conversation] A beat needs at most three choices.");
                this.running = false;
                return;
            }

            var labels = new string[indices.Length];
            var replies = new string[indices.Length];
            var next = new int[indices.Length];
            for (var i = 0; i < indices.Length; i++)
            {
                if (!this.conversation.TryGetNode(indices[i], out var choice)
                    || choice.Kind != ConversationNodeKind.Choice)
                {
                    Debug.LogError("[Conversation] A beat choice is missing.");
                    this.running = false;
                    return;
                }

                labels[i] = choice.Label;
                replies[i] = choice.Reply;
                next[i] = choice.Next;
            }

            this.pendingNext = next;
            this.waiting = true;
            if (this.dialog.TryShow(beat.Speaker, beat.Line, beat.Verb, labels, replies, this.OnChosen))
            {
                return;
            }

            this.waiting = false;
            this.pendingNext = Array.Empty<int>();
            this.running = false;
            Debug.LogWarning("[Conversation] The dialog did not open.");
        }

        private void OnChosen(int optionIndex)
        {
            if (!this.waiting)
            {
                return;
            }

            this.waiting = false;
            if (optionIndex < 0 || optionIndex >= this.pendingNext.Length)
            {
                this.running = false;
                return;
            }

            var next = this.pendingNext[optionIndex];
            this.pendingNext = Array.Empty<int>();
            this.Walk(next);
        }

        private void Finish()
        {
            if (this.finished)
            {
                return;
            }

            this.finished = true;
            this.running = false;
            this.waiting = false;
            this.pendingNext = Array.Empty<int>();
            var finished = this.onFinished;
            this.onFinished = null;
            finished?.Invoke();
        }
    }
}
