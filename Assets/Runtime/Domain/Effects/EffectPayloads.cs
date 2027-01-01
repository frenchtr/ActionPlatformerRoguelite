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
            object source,
            float? magnitude = null,
            float deltaTime = 0f)
        {
            var host = EffectHosts.Resolve(subject);
            var originator = OriginatorOf(host, source);
            var marker = EffectSource.Wrap(source);
            if (magnitude.HasValue)
            {
                return new EffectPayload(host, marker, originator, magnitude.Value, deltaTime);
            }

            return new EffectPayload(host, marker, originator);
        }

        public static GameObject OriginatorOf(IEffectHost host, object source = null)
        {
            if (host?.HostComponent != null)
            {
                return host.HostComponent.gameObject;
            }

            return source as GameObject;
        }
    }
}
