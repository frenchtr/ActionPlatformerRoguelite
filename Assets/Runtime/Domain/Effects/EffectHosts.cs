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
        /// Adapter for untyped subjects such as a condition bank or module.
        /// </summary>
        public static IEffectHost ForObject(object subject)
        {
            return subject == null ? null : new ObjectEffectHost(subject);
        }

        public static IEffectHost Resolve(object subject)
        {
            if (subject == null)
            {
                return null;
            }

            if (subject is IEffectHost host)
            {
                return host;
            }

            if (subject is IRunHost runHost)
            {
                return ForRunHost(runHost);
            }

            if (subject is IHealth health)
            {
                return ForHealth(health);
            }

            return ForObject(subject);
        }
    }
}
