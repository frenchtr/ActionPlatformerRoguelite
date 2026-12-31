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
        {
            this.Id = id ?? string.Empty;
            this.Icon = icon;
            this.StackCount = stackCount;
            this.RemainingDuration = remainingDuration;
            this.Duration = duration;
        }

        public string Id { get; }

        public Sprite Icon { get; }

        public int StackCount { get; }

        public float RemainingDuration { get; }

        public float Duration { get; }
    }
}
