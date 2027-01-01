using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    /// <summary>
    /// Content entry point that builds the effect payload, then invokes templates.
    /// Boons resolve rank into Magnitude before this call.
    /// </summary>
    public static class ContentEffectPayloads
    {
        public static EffectPayload ForBoon(IRunHost host, IBoon boon, float? magnitude = null)
        {
            var effectHost = EffectHosts.ForRunHost(host);
            if (magnitude.HasValue)
            {
                return new EffectPayload(
                    effectHost,
                    EffectSource.FromBoon(boon),
                    EffectPayloads.OriginatorOf(effectHost),
                    magnitude.Value);
            }

            return new EffectPayload(
                effectHost,
                EffectSource.FromBoon(boon),
                EffectPayloads.OriginatorOf(effectHost));
        }

        public static void Apply(
            IReadOnlyList<EffectTemplate> effects,
            IRunHost host,
            IBoon boon,
            float? magnitude = null)
        {
            if (effects == null || effects.Count == 0 || host == null)
            {
                return;
            }

            EffectTemplate.InvokeAll(effects, ForBoon(host, boon, magnitude));
        }
    }
}
