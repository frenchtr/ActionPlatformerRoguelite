using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    public interface IHealOfferingProvider
    {
        void CollectHeals(IRunHost host, ICollection<HealOffering> into);
    }
}
