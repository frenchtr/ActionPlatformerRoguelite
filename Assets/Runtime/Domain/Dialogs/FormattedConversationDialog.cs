using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs
{
    /// <summary>
    /// Runs dialog text through a formatter before the event dialog shows it.
    /// </summary>
    public sealed class FormattedConversationDialog : IConversationDialog
    {
        private readonly IConversationDialog inner;
        private readonly Func<string, string> format;

        public FormattedConversationDialog(IConversationDialog inner, Func<string, string> format)
        {
            this.inner = inner;
            this.format = format ?? (text => text ?? string.Empty);
        }

        public bool TryShow(
            Speaker speaker,
            string line,
            string verb,
            IReadOnlyList<string> options,
            IReadOnlyList<string> replies,
            Action<int> onChosen)
        {
            return this.inner != null
                && this.inner.TryShow(
                    speaker,
                    this.format(line),
                    this.format(verb),
                    this.FormatAll(options),
                    this.FormatAll(replies),
                    onChosen);
        }

        private IReadOnlyList<string> FormatAll(IReadOnlyList<string> values)
        {
            if (values == null)
            {
                return null;
            }

            if (values.Count == 0)
            {
                return values;
            }

            var formatted = new string[values.Count];
            for (var i = 0; i < values.Count; i++)
            {
                formatted[i] = this.format(values[i]);
            }

            return formatted;
        }
    }
}
