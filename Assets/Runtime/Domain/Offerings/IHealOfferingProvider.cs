using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    public interface IHealOfferingProvider
    {
        void CollectHeals(IRunHost host, ICollection<HealOffering> into);
    }
}
