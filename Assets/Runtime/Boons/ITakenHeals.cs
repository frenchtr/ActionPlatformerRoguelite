using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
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
