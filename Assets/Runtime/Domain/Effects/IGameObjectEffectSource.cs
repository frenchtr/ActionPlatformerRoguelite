using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Effect source that is a GameObject. The GameObject stays on this Domain capability.
    /// </summary>
    public interface IGameObjectEffectSource : IEffectSource
    {
        GameObject GameObject { get; }
    }
}
