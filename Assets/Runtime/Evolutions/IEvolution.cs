using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions
{
    public interface IEvolution
    {
        string Id { get; }
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }

        bool IsEligible(IOfferingHost host);
        void Apply(IOfferingHost host);
    }
}
