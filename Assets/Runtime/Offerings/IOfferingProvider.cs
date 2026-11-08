using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOfferingProvider
    {
        OfferingKind Kind { get; }

        void CollectCandidates(IOfferingHost host, ICollection<IOffering> into);
    }
}
