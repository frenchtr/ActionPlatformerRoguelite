using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOffering
    {
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }

        void Apply(IHasHealth recipient);
    }
}
