using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Binding;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Blending;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Director-scoped contribution store cleared once per PlayableGraph evaluation frame.
    /// </summary>
    public sealed class AnimationContributionBuffer
    {
        private readonly Dictionary<PropertyKey, List<AnimationContribution<Vector3>>> vector3Contributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Vector3>>>();

        private readonly Dictionary<PropertyKey, List<AnimationContribution<Quaternion>>> quaternionContributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Quaternion>>>();

        private ulong activeFrameId = ulong.MaxValue;

        public void BeginFrame(ulong frameId)
        {
            if (frameId == this.activeFrameId)
            {
                return;
            }

            this.activeFrameId = frameId;
            this.Clear();
        }

        public void PushVector3(PropertyKey key, Vector3 value, float weight, BlendMode blendMode)
        {
            if (weight <= 0f)
            {
                return;
            }

            if (!this.vector3Contributions.TryGetValue(key, out var list))
            {
                list = new List<AnimationContribution<Vector3>>(4);
                this.vector3Contributions[key] = list;
            }

            list.Add(new AnimationContribution<Vector3>(value, weight, blendMode));
        }

        public void PushQuaternion(PropertyKey key, Quaternion value, float weight, BlendMode blendMode)
        {
            if (weight <= 0f)
            {
                return;
            }

            if (!this.quaternionContributions.TryGetValue(key, out var list))
            {
                list = new List<AnimationContribution<Quaternion>>(4);
                this.quaternionContributions[key] = list;
            }

            list.Add(new AnimationContribution<Quaternion>(value, weight, blendMode));
        }

        public bool HasVector3Contributions(PropertyKey key)
        {
            return this.vector3Contributions.TryGetValue(key, out var list) && list.Count > 0;
        }

        public bool HasQuaternionContributions(PropertyKey key)
        {
            return this.quaternionContributions.TryGetValue(key, out var list) && list.Count > 0;
        }

        public void FlushVector3(PropertyKey key, Vector3 rest, IAnimatedProperty<Vector3> property)
        {
            if (property == null)
            {
                return;
            }

            if (!this.vector3Contributions.TryGetValue(key, out var list) || list.Count == 0)
            {
                return;
            }

            property.Write(Vector3ContributionBlender.Instance.Blend(rest, list));
        }

        public void FlushQuaternion(PropertyKey key, Quaternion rest, IAnimatedProperty<Quaternion> property)
        {
            if (property == null)
            {
                return;
            }

            if (!this.quaternionContributions.TryGetValue(key, out var list) || list.Count == 0)
            {
                return;
            }

            property.Write(QuaternionContributionBlender.Instance.Blend(rest, list));
        }

        public void Clear()
        {
            foreach (var pair in this.vector3Contributions)
            {
                pair.Value.Clear();
            }

            foreach (var pair in this.quaternionContributions)
            {
                pair.Value.Clear();
            }
        }
    }
}
