using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Pure helper mapping a health ratio onto the boss's current <see cref="BossPhase"/>.
    /// Phases are expected in descending <see cref="BossPhase.HealthThreshold"/> order.
    /// </summary>
    public static class BossPhaseTuning
    {
        public static int IndexFor(float currentHealth, float maximumHealth, IReadOnlyList<BossPhase> phases)
        {
            if (phases == null || phases.Count == 0 || maximumHealth <= 0f)
            {
                return 0;
            }

            var ratio = currentHealth / maximumHealth;
            var index = 0;
            for (var i = 1; i < phases.Count; i++)
            {
                if (ratio <= phases[i].HealthThreshold)
                {
                    index = i;
                }
            }

            return index;
        }
    }
}
