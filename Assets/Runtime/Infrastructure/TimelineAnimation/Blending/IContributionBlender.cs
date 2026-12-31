using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    public interface IContributionBlender<T> where T : struct
    {
        T Blend(T rest, IReadOnlyList<AnimationContribution<T>> contributions);
    }
}
