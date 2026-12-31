using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Evolutions
{
    public interface IEvolution
    {
        string Id { get; }
        string DisplayName { get; }
        string Description { get; }
        Sprite Icon { get; }

        bool IsEligible(IRunHost host);
        void Apply(IRunHost host);
    }
}
