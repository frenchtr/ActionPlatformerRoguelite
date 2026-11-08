using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOffering
    {
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }
        OfferingKind Kind { get; }

        bool CanOffer(IOfferingHost host);
        void Apply(IOfferingHost host);
    }
}
