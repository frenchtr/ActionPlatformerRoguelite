using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending
{
    /// <summary>
    /// Blends quaternion override and additive contributions in quaternion space.
    /// </summary>
    public sealed class QuaternionContributionBlender : IContributionBlender<Quaternion>
    {
        public static readonly QuaternionContributionBlender Instance = new QuaternionContributionBlender();

        private const float WeightEpsilon = 1e-5f;

        public Quaternion Blend(Quaternion rest, IReadOnlyList<AnimationContribution<Quaternion>> contributions)
        {
            if (contributions == null || contributions.Count == 0)
            {
                return rest;
            }

            var overrideAccum = new Quaternion(0f, 0f, 0f, 0f);
            var overrideWeight = 0f;
            var additive = Quaternion.identity;

            for (var i = 0; i < contributions.Count; i++)
            {
                var contribution = contributions[i];
                if (contribution.Weight <= WeightEpsilon)
                {
                    continue;
                }

                if (contribution.BlendMode == BlendMode.Additive)
                {
                    var weightedDelta = Quaternion.Slerp(Quaternion.identity, contribution.Value, contribution.Weight);
                    additive = additive * weightedDelta;
                }
                else
                {
                    var value = contribution.Value;
                    if (overrideWeight > WeightEpsilon && Quaternion.Dot(overrideAccum, value) < 0f)
                    {
                        value = new Quaternion(-value.x, -value.y, -value.z, -value.w);
                    }

                    overrideAccum = Scale(overrideAccum, 1f);
                    overrideAccum = Add(overrideAccum, Scale(value, contribution.Weight));
                    overrideWeight += contribution.Weight;
                }
            }

            Quaternion blended;
            if (overrideWeight <= WeightEpsilon)
            {
                blended = rest;
            }
            else
            {
                var averaged = NormalizeSafe(Scale(overrideAccum, 1f / overrideWeight));
                blended = Quaternion.Slerp(rest, averaged, Mathf.Clamp01(overrideWeight));
            }

            return blended * additive;
        }

        private static Quaternion Scale(Quaternion q, float scale)
        {
            return new Quaternion(q.x * scale, q.y * scale, q.z * scale, q.w * scale);
        }

        private static Quaternion Add(Quaternion a, Quaternion b)
        {
            return new Quaternion(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        }

        private static Quaternion NormalizeSafe(Quaternion q)
        {
            var mag = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (mag <= WeightEpsilon)
            {
                return Quaternion.identity;
            }

            var inv = 1f / mag;
            return new Quaternion(q.x * inv, q.y * inv, q.z * inv, q.w * inv);
        }
    }
}
