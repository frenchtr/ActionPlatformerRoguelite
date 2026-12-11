using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public interface IBoon
    {
        string Id { get; }

        string DisplayName { get; }

        string Description { get; }

        Sprite Icon { get; }

        BoonKind Kind { get; }

        /// <summary>
        /// Build directions this boon belongs to. Empty means it is not part of a named direction.
        /// </summary>
        IReadOnlyList<BuildTag> Tags { get; }

        bool CanApply(IRunHost host);

        void Apply(IRunHost host);
    }
}
