using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    public interface IHealOfferingProvider
    {
        void CollectHeals(IRunHost host, ICollection<HealOffering> into);
    }
}
