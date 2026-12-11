using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public interface IBoonProvider
    {
        BoonKind Kind { get; }

        void CollectBoons(IRunHost host, ICollection<IBoon> into);
    }
}
