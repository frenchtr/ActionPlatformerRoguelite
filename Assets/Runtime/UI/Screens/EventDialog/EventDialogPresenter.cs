using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public sealed class EventDialogPresenter
    {
        private readonly IEventDialogView view;
        private readonly Action<int> onChosen;

        private string line = string.Empty;
        private IReadOnlyList<string> options = Array.Empty<string>();
        private bool isOpen;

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
            this.line = content.Line ?? string.Empty;
            this.options = new[]
            {
                content.OptionA ?? string.Empty,
                content.OptionB ?? string.Empty,
                content.OptionC ?? string.Empty,
            };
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
            if (!this.isOpen || index < 0 || index >= this.options.Count)
            {
                return false;
            }

            this.isOpen = false;
            this.view.Hide();
            this.onChosen?.Invoke(index);
            return true;
        }

        private void OnOptionChosen(int index)
        {
            this.TryChoose(index);
        }
    }
}
