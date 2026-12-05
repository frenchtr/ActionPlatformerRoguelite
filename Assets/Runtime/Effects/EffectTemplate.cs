using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// ScriptableObject factory for <see cref="IEffect"/> commands.
    /// </summary>
    public abstract class EffectTemplate : ScriptableObject, IEffectTemplate
    {
        public abstract IEffect Create();
    }
}
