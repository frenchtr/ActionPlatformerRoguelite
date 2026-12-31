using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    public sealed class ColorContributionBlender : IContributionBlender<Color>
    {
        public static readonly ColorContributionBlender Instance = new ColorContributionBlender();

        private const float WeightEpsilon = 1e-5f;

        public Color Blend(Color rest, IReadOnlyList<AnimationContribution<Color>> contributions)
        {
            if (contributions == null || contributions.Count == 0)
            {
                return rest;
            }

            var overrideSum = new Color(0f, 0f, 0f, 0f);
            var overrideWeight = 0f;
            var additive = new Color(0f, 0f, 0f, 0f);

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

            Color blended;
            if (overrideWeight <= WeightEpsilon)
            {
                blended = rest;
            }
            else
            {
                var averaged = overrideSum / overrideWeight;
                blended = Color.Lerp(rest, averaged, Mathf.Clamp01(overrideWeight));
            }

            return blended + additive;
        }
    }
}
