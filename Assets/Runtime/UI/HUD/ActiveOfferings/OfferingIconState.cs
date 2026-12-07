using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public readonly struct OfferingIconState
    {
        public OfferingIconState(string id, Sprite icon, int stackCount)
        {
            this.Id = id ?? string.Empty;
            this.Icon = icon;
            this.StackCount = stackCount;
        }

        public string Id { get; }

        public Sprite Icon { get; }

        public int StackCount { get; }
    }
}
