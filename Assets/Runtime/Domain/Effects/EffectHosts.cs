using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Builds the typed host adapters used by <see cref="IEffectsGrants"/>.
    /// </summary>
    public static class EffectHosts
    {
        public static IEffectHost ForRunHost(IRunHost host)
        {
            return host == null ? null : new RunHostEffectHost(host);
        }

        public static IEffectHost ForHealth(IHealth health)
        {
            return health == null ? null : new HealthEffectHost(health);
        }

        /// <summary>
        /// Adapter for untyped subjects created by legacy effect assets until the
        /// template creation seam is removed.
        /// </summary>
        public static IEffectHost ForObject(object subject)
        {
            return subject == null ? null : new ObjectEffectHost(subject);
        }
    }
}
