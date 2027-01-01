using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Runtime boon instances owned this run, keyed by template identity.
    /// </summary>
    public interface IBoonInstances
    {
        IReadOnlyList<BoonInstance> Owned { get; }

        BoonInstance Find(IBoonTemplate template);

        int Rank(IBoonTemplate template);

        BoonInstance Grant(IBoonTemplate template);

        void Clear();
    }
}
