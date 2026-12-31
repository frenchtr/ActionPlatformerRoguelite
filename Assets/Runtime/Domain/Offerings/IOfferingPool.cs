using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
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
