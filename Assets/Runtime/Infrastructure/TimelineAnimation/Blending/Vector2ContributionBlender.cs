using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    public sealed class Vector2ContributionBlender : IContributionBlender<Vector2>
    {
        public static readonly Vector2ContributionBlender Instance = new Vector2ContributionBlender();

        private const float WeightEpsilon = 1e-5f;

        public Vector2 Blend(Vector2 rest, IReadOnlyList<AnimationContribution<Vector2>> contributions)
        {
            if (contributions == null || contributions.Count == 0)
            {
                return rest;
            }

            var overrideSum = Vector2.zero;
            var overrideWeight = 0f;
            var additive = Vector2.zero;

            for (var i = 0; i < contributions.Count; i++)
            {
                var contribution = contributions[i];
                if (contribution.Weight <= WeightEpsilon)
                {
                    continue;
                }

                if (contribution.BlendMode == BlendMode.Additive)
                {
                    additive += contribution.Value * contribution.Weight;
                }
                else
                {
                    overrideSum += contribution.Value * contribution.Weight;
                    overrideWeight += contribution.Weight;
                }
            }

            Vector2 blended;
            if (overrideWeight <= WeightEpsilon)
            {
                blended = rest;
            }
            else
            {
                var averaged = overrideSum / overrideWeight;
                blended = Vector2.Lerp(rest, averaged, Mathf.Clamp01(overrideWeight));
            }

            return blended + additive;
        }
    }
}
