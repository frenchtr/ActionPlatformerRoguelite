using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Builds <see cref="EffectPayload"/> values for grants and tests.
    /// </summary>
    public static class EffectPayloads
    {
        public static EffectPayload From(
            object subject,
            IEffectSource source,
            float? magnitude = null,
            float deltaTime = 0f)
        {
            var host = EffectHosts.Resolve(subject);
            var originator = OriginatorOf(host, source);
            if (magnitude.HasValue)
            {
                return new EffectPayload(host, source, originator, magnitude.Value, deltaTime);
            }

            return new EffectPayload(host, source, originator);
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
