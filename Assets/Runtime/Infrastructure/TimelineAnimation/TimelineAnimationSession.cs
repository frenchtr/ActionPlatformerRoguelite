using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Per-director session hosting the contribution buffer and rest values.
    /// Added automatically by tween tracks when missing.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class TimelineAnimationSession : MonoBehaviour
    {
        private readonly Dictionary<EntityId, TransformRestPose> transformRests =
            new Dictionary<EntityId, TransformRestPose>();

        private readonly Dictionary<PropertyKey, float> floatRests = new Dictionary<PropertyKey, float>();
        private readonly Dictionary<PropertyKey, Vector2> vector2Rests = new Dictionary<PropertyKey, Vector2>();
        private readonly Dictionary<PropertyKey, Color> colorRests = new Dictionary<PropertyKey, Color>();

        public AnimationContributionBuffer Buffer { get; } = new AnimationContributionBuffer();

        public TransformRestPose GetOrCaptureTransformRest(Transform transform)
        {
            var id = transform.GetEntityId();
            if (this.transformRests.TryGetValue(id, out var pose))
            {
                return pose;
            }

            pose = TransformRestPose.Capture(transform);
            this.transformRests[id] = pose;
            return pose;
        }

        /// <summary>Backward-compatible alias. </summary>
        public TransformRestPose GetOrCaptureRest(Transform transform)
        {
            return this.GetOrCaptureTransformRest(transform);
        }

        public float GetOrCaptureFloat(PropertyKey key, float current)
        {
            if (this.floatRests.TryGetValue(key, out var rest))
            {
                return rest;
            }

            this.floatRests[key] = current;
            return current;
        }

        public Vector2 GetOrCaptureVector2(PropertyKey key, Vector2 current)
        {
            if (this.vector2Rests.TryGetValue(key, out var rest))
            {
                return rest;
            }

            this.vector2Rests[key] = current;
            return current;
        }

        public Color GetOrCaptureColor(PropertyKey key, Color current)
        {
            if (this.colorRests.TryGetValue(key, out var rest))
            {
                return rest;
            }

            this.colorRests[key] = current;
            return current;
        }

        public void ResetRestPoses()
        {
            this.transformRests.Clear();
            this.floatRests.Clear();
            this.vector2Rests.Clear();
            this.colorRests.Clear();
        }

        internal static TimelineAnimationSession GetOrCreate(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            var session = host.GetComponent<TimelineAnimationSession>();
            if (session != null)
            {
                return session;
            }

            session = host.AddComponent<TimelineAnimationSession>();
            session.hideFlags = HideFlags.DontSave;
            return session;
        }
    }
}
