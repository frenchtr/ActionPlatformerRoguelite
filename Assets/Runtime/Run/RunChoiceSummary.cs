using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public readonly struct RunChoiceSummary
    {
        public string Id { get; init; }
        public string Title { get; init; }
        public string Description { get; init; }
        public Sprite Icon { get; init; }
        public RunChoiceSource Source { get; init; }
    }
}
