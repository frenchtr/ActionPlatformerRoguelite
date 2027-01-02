using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons
{
    /// <summary>
    /// One card's presentation: icon, display name, description, and rank text.
    /// Gameplay code does not read this view.
    /// </summary>
    public sealed class BoonView
    {
        public BoonView(Sprite icon, string displayName, string description, string rankText)
        {
            this.Icon = icon;
            this.DisplayName = displayName ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.RankText = rankText ?? string.Empty;
        }

        public Sprite Icon { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public string RankText { get; }
    }
}
