using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IHealOfferingProvider
    {
        void CollectHeals(IRunHost host, ICollection<HealOffering> into);
    }
}
