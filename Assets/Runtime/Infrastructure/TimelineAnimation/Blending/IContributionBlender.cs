using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    public interface IContributionBlender<T> where T : struct
    {
        T Blend(T rest, IReadOnlyList<AnimationContribution<T>> contributions);
    }
}
