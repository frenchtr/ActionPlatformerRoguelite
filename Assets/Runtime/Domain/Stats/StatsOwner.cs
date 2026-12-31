using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Stats owner. Named stats for a body or build.
    /// </summary>
    public sealed class StatsOwner : IStats
    {
        private readonly Dictionary<string, IStat> stats = new();

        public IStat Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            return this.stats.TryGetValue(id, out var stat) ? stat : null;
        }

        public void Set(string id, IStat stat)
        {
            if (string.IsNullOrEmpty(id))
            {
                return;
            }

            this.stats[id] = stat;
        }
    }
}
