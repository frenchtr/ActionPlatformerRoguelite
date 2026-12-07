namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public readonly struct EventDialogContent
    {
        public EventDialogContent(string line, string optionA, string optionB, string optionC)
        {
            this.Line = line ?? string.Empty;
            this.OptionA = optionA ?? string.Empty;
            this.OptionB = optionB ?? string.Empty;
            this.OptionC = optionC ?? string.Empty;
        }

        public string Line { get; }

        public string OptionA { get; }

        public string OptionB { get; }

        public string OptionC { get; }

        public bool IsComplete =>
            !string.IsNullOrWhiteSpace(this.Line)
            && !string.IsNullOrWhiteSpace(this.OptionA)
            && !string.IsNullOrWhiteSpace(this.OptionB)
            && !string.IsNullOrWhiteSpace(this.OptionC);
    }
}
