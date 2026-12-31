using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    public readonly struct EventDialogContent
    {
        public const int MaxOptionCount = 3;

        private readonly string[] options;

        public EventDialogContent(string line, string optionA, string optionB, string optionC)
            : this(line, new[] { optionA, optionB, optionC })
        {
        }

        public EventDialogContent(
            string line,
            IReadOnlyList<string> options,
            string speaker = null,
            string role = null,
            string verb = null,
            EventDialogTrade trade = default)
        {
            this.Speaker = speaker ?? string.Empty;
            this.Role = role ?? string.Empty;
            this.Line = line ?? string.Empty;
            this.Verb = verb ?? string.Empty;
            this.Trade = trade;
            var count = options != null ? options.Count : 0;
            this.options = new string[count];
            for (var i = 0; i < count; i++)
            {
                this.options[i] = options[i] ?? string.Empty;
            }
        }

        public string Speaker { get; }

        public string Role { get; }

        public string Line { get; }

        public string Verb { get; }

        public EventDialogTrade Trade { get; }

        public IReadOnlyList<string> Options => this.options ?? System.Array.Empty<string>();

        public string OptionA => this.OptionAt(0);

        public string OptionB => this.OptionAt(1);

        public string OptionC => this.OptionAt(2);

        public bool IsComplete
        {
            get
            {
                if ((string.IsNullOrWhiteSpace(this.Line) && string.IsNullOrWhiteSpace(this.Verb))
                    || this.options == null)
                {
                    return false;
                }

                if (this.options.Length < 1 || this.options.Length > MaxOptionCount)
                {
                    return false;
                }

                for (var i = 0; i < this.options.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(this.options[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private string OptionAt(int index)
        {
            return this.options != null && index >= 0 && index < this.options.Length
                ? this.options[index] ?? string.Empty
                : string.Empty;
        }
    }
}
