using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Director-scoped contribution store cleared once per PlayableGraph evaluation frame.
    /// </summary>
    public sealed class AnimationContributionBuffer
    {
        private readonly Dictionary<PropertyKey, List<AnimationContribution<float>>> floatContributions =
            new Dictionary<PropertyKey, List<AnimationContribution<float>>>();

        private readonly Dictionary<PropertyKey, List<AnimationContribution<Vector2>>> vector2Contributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Vector2>>>();

        private readonly Dictionary<PropertyKey, List<AnimationContribution<Vector3>>> vector3Contributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Vector3>>>();

        private readonly Dictionary<PropertyKey, List<AnimationContribution<Quaternion>>> quaternionContributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Quaternion>>>();

        private readonly Dictionary<PropertyKey, List<AnimationContribution<Color>>> colorContributions =
            new Dictionary<PropertyKey, List<AnimationContribution<Color>>>();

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

        public void PushFloat(PropertyKey key, float value, float weight, BlendMode blendMode)
        {
            this.Push(this.floatContributions, key, value, weight, blendMode);
        }

        public void PushVector2(PropertyKey key, Vector2 value, float weight, BlendMode blendMode)
        {
            this.Push(this.vector2Contributions, key, value, weight, blendMode);
        }

        public void PushVector3(PropertyKey key, Vector3 value, float weight, BlendMode blendMode)
        {
            this.Push(this.vector3Contributions, key, value, weight, blendMode);
        }

        public void PushQuaternion(PropertyKey key, Quaternion value, float weight, BlendMode blendMode)
        {
            this.Push(this.quaternionContributions, key, value, weight, blendMode);
        }

        public void PushColor(PropertyKey key, Color value, float weight, BlendMode blendMode)
        {
            this.Push(this.colorContributions, key, value, weight, blendMode);
        }

        public bool HasFloatContributions(PropertyKey key) => this.Has(this.floatContributions, key);

        public bool HasVector2Contributions(PropertyKey key) => this.Has(this.vector2Contributions, key);

        public bool HasVector3Contributions(PropertyKey key) => this.Has(this.vector3Contributions, key);

        public bool HasQuaternionContributions(PropertyKey key) => this.Has(this.quaternionContributions, key);

        public bool HasColorContributions(PropertyKey key) => this.Has(this.colorContributions, key);

        public void FlushFloat(PropertyKey key, float rest, IAnimatedProperty<float> property)
        {
            this.Flush(this.floatContributions, key, rest, property, FloatContributionBlender.Instance);
        }

        public void FlushVector2(PropertyKey key, Vector2 rest, IAnimatedProperty<Vector2> property)
        {
            this.Flush(this.vector2Contributions, key, rest, property, Vector2ContributionBlender.Instance);
        }

        public void FlushVector3(PropertyKey key, Vector3 rest, IAnimatedProperty<Vector3> property)
        {
            this.Flush(this.vector3Contributions, key, rest, property, Vector3ContributionBlender.Instance);
        }

        public void FlushQuaternion(PropertyKey key, Quaternion rest, IAnimatedProperty<Quaternion> property)
        {
            this.Flush(this.quaternionContributions, key, rest, property, QuaternionContributionBlender.Instance);
        }

        public void FlushColor(PropertyKey key, Color rest, IAnimatedProperty<Color> property)
        {
            this.Flush(this.colorContributions, key, rest, property, ColorContributionBlender.Instance);
        }

        public void Clear()
        {
            this.ClearLists(this.floatContributions);
            this.ClearLists(this.vector2Contributions);
            this.ClearLists(this.vector3Contributions);
            this.ClearLists(this.quaternionContributions);
            this.ClearLists(this.colorContributions);
        }

        private void Push<T>(
            Dictionary<PropertyKey, List<AnimationContribution<T>>> store,
            PropertyKey key,
            T value,
            float weight,
            BlendMode blendMode) where T : struct
        {
            if (weight <= 0f)
            {
                return;
            }

            if (!store.TryGetValue(key, out var list))
            {
                list = new List<AnimationContribution<T>>(4);
                store[key] = list;
            }

            list.Add(new AnimationContribution<T>(value, weight, blendMode));
        }

        private bool Has<T>(Dictionary<PropertyKey, List<AnimationContribution<T>>> store, PropertyKey key)
            where T : struct
        {
            return store.TryGetValue(key, out var list) && list.Count > 0;
        }

        private void Flush<T>(
            Dictionary<PropertyKey, List<AnimationContribution<T>>> store,
            PropertyKey key,
            T rest,
            IAnimatedProperty<T> property,
            IContributionBlender<T> blender) where T : struct
        {
            if (property == null)
            {
                return;
            }

            if (!store.TryGetValue(key, out var list) || list.Count == 0)
            {
                return;
            }

            property.Write(blender.Blend(rest, list));
        }

        private void ClearLists<T>(Dictionary<PropertyKey, List<AnimationContribution<T>>> store) where T : struct
        {
            foreach (var pair in store)
            {
                pair.Value.Clear();
            }
        }
    }
}
