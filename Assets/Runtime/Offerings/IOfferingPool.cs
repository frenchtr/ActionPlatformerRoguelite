using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOfferingPool
    {
        IReadOnlyList<IOffering> Draw(
            int count,
            IOfferingHost host,
            System.Random random = null,
            IReadOnlyCollection<IOffering> exclude = null);
    }
}
