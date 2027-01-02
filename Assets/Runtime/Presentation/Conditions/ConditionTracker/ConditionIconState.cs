using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    public readonly struct ConditionIconState
    {
        public ConditionIconState(
            string id,
            Sprite icon,
            int stackCount,
            float remainingDuration,
            float duration)
            : this(id, icon, stackCount, remainingDuration, duration, string.Empty, string.Empty)
        {
        }

        public ConditionIconState(
            string id,
            Sprite icon,
            int stackCount,
            float remainingDuration,
            float duration,
            string title,
            string description)
        {
            this.Id = id ?? string.Empty;
            this.Icon = icon;
            this.StackCount = stackCount;
            this.RemainingDuration = remainingDuration;
            this.Duration = duration;
            this.Title = title ?? string.Empty;
            this.Description = description ?? string.Empty;
        }

        public string Id { get; }

        public Sprite Icon { get; }

        public int StackCount { get; }

        public float RemainingDuration { get; }

        public float Duration { get; }

        public string Title { get; }

        public string Description { get; }

        public TooltipContent ToTooltip()
        {
            var subtitle = this.StackCount > 1 ? this.StackCount + " Stacks" : string.Empty;
            return TooltipContent.Simple(this.Icon, this.Title, this.Description, subtitle);
        }
    }
}
