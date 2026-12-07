using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOffering
    {
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }
        OfferingKind Kind { get; }

        /// <summary>
        /// Build directions this card belongs to. Empty means it is not part of a named direction.
        /// </summary>
        IReadOnlyList<BuildTag> Tags { get; }

        bool CanOffer(IOfferingHost host);
        void Apply(IOfferingHost host);
    }
}
