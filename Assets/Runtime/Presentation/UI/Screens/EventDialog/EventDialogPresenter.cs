using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    public sealed class EventDialogPresenter
    {
        public const string ContinueLabel = "Continue";

        private readonly IEventDialogView view;
        private readonly Action<int> onChosen;

        private string speaker = string.Empty;
        private string role = string.Empty;
        private string line = string.Empty;
        private string verb = string.Empty;
        private IReadOnlyList<string> options = Array.Empty<string>();
        private IReadOnlyList<string> replies = Array.Empty<string>();
        private EventDialogTrade trade;
        private bool isOpen;
        private bool awaitingDismiss;
        private int committedIndex = -1;

        public EventDialogPresenter(IEventDialogView view, Action<int> onChosen)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.onChosen = onChosen;
        }

        public bool IsOpen => this.isOpen;

        public string Speaker => this.speaker;

        public string Role => this.role;

        public string Line => this.line;

        public string Verb => this.verb;

        public IReadOnlyList<string> Options => this.options;

        public EventDialogTrade Trade => this.trade;

        public void Initialize()
        {
            this.view.OptionChosen += this.OnOptionChosen;
        }

        public void Dispose()
        {
            this.view.OptionChosen -= this.OnOptionChosen;
            this.isOpen = false;
        }

        public void Open(EventDialogContent content)
        {
            this.Open(content, null);
        }

        public void Open(EventDialogContent content, IReadOnlyList<string> replies)
        {
            this.speaker = content.Speaker ?? string.Empty;
            this.role = content.Role ?? string.Empty;
            this.line = content.Line ?? string.Empty;
            this.verb = content.Verb ?? string.Empty;
            this.options = CopyReplies(content.Options);
            this.replies = CopyReplies(replies);
            this.trade = content.Trade;
            this.awaitingDismiss = false;
            this.committedIndex = -1;
            this.isOpen = true;
            this.view.Show(this.speaker, this.role, this.line, this.verb, this.options, this.trade);
        }

        public void Close()
        {
            this.isOpen = false;
            this.view.Hide();
        }

        public bool TryChoose(int index)
        {
            if (!this.isOpen)
            {
                return false;
            }

            if (this.awaitingDismiss)
            {
                if (index != 0)
                {
                    return false;
                }

                this.Complete(this.committedIndex);
                return true;
            }

            if (index < 0 || index >= this.options.Count)
            {
                return false;
            }

            var reply = index < this.replies.Count ? this.replies[index] : null;
            if (string.IsNullOrWhiteSpace(reply))
            {
                this.Complete(index);
                return true;
            }

            this.committedIndex = index;
            this.awaitingDismiss = true;
            this.line = reply;
            this.verb = string.Empty;
            this.trade = default;
            this.options = new[] { ContinueLabel };
            this.view.Show(this.speaker, this.role, this.line, this.verb, this.options, this.trade);
            return true;
        }

        private void Complete(int index)
        {
            this.isOpen = false;
            this.awaitingDismiss = false;
            this.view.Hide();
            this.onChosen?.Invoke(index);
        }

        private static IReadOnlyList<string> CopyReplies(IReadOnlyList<string> replies)
        {
            if (replies == null || replies.Count == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[replies.Count];
            for (var i = 0; i < replies.Count; i++)
            {
                copy[i] = replies[i] ?? string.Empty;
            }

            return copy;
        }

        private void OnOptionChosen(int index)
        {
            this.TryChoose(index);
        }
    }
}
