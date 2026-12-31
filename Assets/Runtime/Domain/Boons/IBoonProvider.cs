using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public interface IBoonProvider
    {
        BoonKind Kind { get; }

        void CollectBoons(IRunHost host, ICollection<IBoon> into);
    }
}
