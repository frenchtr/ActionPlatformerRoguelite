using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    /// <summary>
    /// Blends Vector3 override and additive contributions against a rest value.
    /// </summary>
    public sealed class Vector3ContributionBlender : IContributionBlender<Vector3>
    {
        public static readonly Vector3ContributionBlender Instance = new Vector3ContributionBlender();

        private const float WeightEpsilon = 1e-5f;

        public Vector3 Blend(Vector3 rest, IReadOnlyList<AnimationContribution<Vector3>> contributions)
        {
            if (contributions == null || contributions.Count == 0)
            {
                return rest;
            }

            var overrideSum = Vector3.zero;
            var overrideWeight = 0f;
            var additive = Vector3.zero;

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

            Vector3 blended;
            if (overrideWeight <= WeightEpsilon)
            {
                blended = rest;
            }
            else
            {
                var averaged = overrideSum / overrideWeight;
                blended = Vector3.Lerp(rest, averaged, Mathf.Clamp01(overrideWeight));
            }

            return blended + additive;
        }
    }
}
