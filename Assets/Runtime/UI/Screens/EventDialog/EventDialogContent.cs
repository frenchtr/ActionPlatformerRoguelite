using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public readonly struct EventDialogContent
    {
        public const int MaxOptionCount = 3;

        private readonly string[] options;

        public EventDialogContent(string line, string optionA, string optionB, string optionC)
            : this(line, new[] { optionA, optionB, optionC })
        {
        }

        public EventDialogContent(string line, IReadOnlyList<string> options)
        {
            this.Line = line ?? string.Empty;
            var count = options != null ? options.Count : 0;
            this.options = new string[count];
            for (var i = 0; i < count; i++)
            {
                this.options[i] = options[i] ?? string.Empty;
            }
        }

        public string Line { get; }

        public IReadOnlyList<string> Options => this.options ?? System.Array.Empty<string>();

        public string OptionA => this.OptionAt(0);

        public string OptionB => this.OptionAt(1);

        public string OptionC => this.OptionAt(2);

        public bool IsComplete
        {
            get
            {
                if (string.IsNullOrWhiteSpace(this.Line) || this.options == null)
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
