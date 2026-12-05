using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Per-director session hosting the contribution buffer and transform rest poses.
    /// Added automatically by <see cref="Tracks.TransformTweenTrack"/> when missing.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class TimelineAnimationSession : MonoBehaviour
    {
        private readonly Dictionary<EntityId, TransformRestPose> restPoses = new Dictionary<EntityId, TransformRestPose>();

        public AnimationContributionBuffer Buffer { get; } = new AnimationContributionBuffer();

        public TransformRestPose GetOrCaptureRest(Transform transform)
        {
            var id = transform.GetEntityId();
            if (this.restPoses.TryGetValue(id, out var pose))
            {
                return pose;
            }

            pose = TransformRestPose.Capture(transform);
            this.restPoses[id] = pose;
            return pose;
        }

        public void ResetRestPoses()
        {
            this.restPoses.Clear();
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
