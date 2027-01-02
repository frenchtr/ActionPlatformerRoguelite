using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    /// <summary>
    /// Content entry point that builds the effect context, then invokes templates.
    /// Boons resolve rank into Magnitude before this call.
    /// </summary>
    public static class ContentEffectContexts
    {
        public static EffectContext ForBoon(IRunHost host, IBoon boon, float? magnitude = null)
        {
            var effectHost = EffectHosts.ForRunHost(host);
            if (magnitude.HasValue)
            {
                return new EffectContext(
                    effectHost,
                    boon,
                    EffectContexts.OriginatorOf(effectHost),
                    magnitude.Value);
            }

            return new EffectContext(
                effectHost,
                boon,
                EffectContexts.OriginatorOf(effectHost));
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
