using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    /// <summary>
    /// The two boons on a trade screen. Absent on every other dialog beat.
    /// </summary>
    public readonly struct EventDialogTrade
    {
        public const string DefaultPrompt = "Trade";

        public EventDialogTrade(
            Sprite sacrifice,
            string sacrificeName,
            Sprite replacement,
            string replacementName,
            string prompt)
        {
            this.Sacrifice = sacrifice;
            this.SacrificeName = sacrificeName ?? string.Empty;
            this.Replacement = replacement;
            this.ReplacementName = replacementName ?? string.Empty;
            this.Prompt = string.IsNullOrWhiteSpace(prompt) ? DefaultPrompt : prompt;
            this.IsShown = true;
        }

        public Sprite Sacrifice { get; }

        public string SacrificeName { get; }

        public Sprite Replacement { get; }

        public string ReplacementName { get; }

        public string Prompt { get; }

        public bool IsShown { get; }
    }
}
