using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public readonly struct BoonGrantedSignal
    {
        public string Id { get; init; }

        public string DisplayName { get; init; }

        public string Description { get; init; }

        public Sprite Icon { get; init; }

        public RunChoiceSource Source { get; init; }
    }
}
