using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOfferingPool
    {
        IReadOnlyList<OfferingChoice> Draw(
            int count,
            IRunHost host,
            System.Random random = null,
            IReadOnlyCollection<OfferingChoice> exclude = null);
    }
}
