using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Relics
{
    public interface IRelic
    {
        string Id { get; }
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }

        void OnAcquired(IRunHost host);
    }
}
