using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    public sealed class FloatContributionBlender : IContributionBlender<float>
    {
        public static readonly FloatContributionBlender Instance = new FloatContributionBlender();

        private const float WeightEpsilon = 1e-5f;

        public float Blend(float rest, IReadOnlyList<AnimationContribution<float>> contributions)
        {
            if (contributions == null || contributions.Count == 0)
            {
                return rest;
            }

            var overrideSum = 0f;
            var overrideWeight = 0f;
            var additive = 0f;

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

            float blended;
            if (overrideWeight <= WeightEpsilon)
            {
                blended = rest;
            }
            else
            {
                var averaged = overrideSum / overrideWeight;
                blended = Mathf.Lerp(rest, averaged, Mathf.Clamp01(overrideWeight));
            }

            return blended + additive;
        }
    }
}
