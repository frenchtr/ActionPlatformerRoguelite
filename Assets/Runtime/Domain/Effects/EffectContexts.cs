using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Builds <see cref="EffectContext"/> values for grants and tests.
    /// </summary>
    public static class EffectContexts
    {
        public static EffectContext From(
            object subject,
            IEffectSource source,
            float? magnitude = null,
            float deltaTime = 0f)
        {
            var host = EffectHosts.Resolve(subject);
            var originator = OriginatorOf(host, source);
            if (magnitude.HasValue)
            {
                return new EffectContext(host, source, originator, magnitude.Value, deltaTime);
            }

            return new EffectContext(host, source, originator);
        }

        public static GameObject OriginatorOf(IEffectHost host, IEffectSource source = null)
        {
            if (host?.HostComponent != null)
            {
                return host.HostComponent.gameObject;
            }

            if (source is IGameObjectEffectSource identity)
            {
                return identity.GameObject;
            }

            return (source as Component)?.gameObject;
        }
    }
}
