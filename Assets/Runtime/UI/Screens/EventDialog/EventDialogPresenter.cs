using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public sealed class EventDialogPresenter
    {
        public const string ContinueLabel = "Continue";

        private readonly IEventDialogView view;
        private readonly Action<int> onChosen;

        private string line = string.Empty;
        private IReadOnlyList<string> options = Array.Empty<string>();
        private IReadOnlyList<string> replies = Array.Empty<string>();
        private bool isOpen;
        private bool awaitingDismiss;
        private int committedIndex = -1;

        public EventDialogPresenter(IEventDialogView view, Action<int> onChosen)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.onChosen = onChosen;
        }

        public bool IsOpen => this.isOpen;

        public string Line => this.line;

        public IReadOnlyList<string> Options => this.options;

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
            this.line = content.Line ?? string.Empty;
            this.options = new[]
            {
                content.OptionA ?? string.Empty,
                content.OptionB ?? string.Empty,
                content.OptionC ?? string.Empty,
            };
            this.replies = CopyReplies(replies);
            this.awaitingDismiss = false;
            this.committedIndex = -1;
            this.isOpen = true;
            this.view.Show(this.line, this.options);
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
            this.options = new[] { ContinueLabel };
            this.view.Show(this.line, this.options);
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
