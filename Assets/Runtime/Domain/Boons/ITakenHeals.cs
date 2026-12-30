using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Unique heals already accepted during the current run. A heal is not a boon.
    /// </summary>
    public interface ITakenHeals
    {
        bool Contains(HealOffering heal);

        void Mark(HealOffering heal);

        void Clear();

        void CopyTo(List<HealOffering> destination);
    }
}
