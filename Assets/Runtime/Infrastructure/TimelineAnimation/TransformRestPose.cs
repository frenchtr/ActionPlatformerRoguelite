using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Binding baseline captured once per graph evaluation session for relative/additive math.
    /// </summary>
    public struct TransformRestPose
    {
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
        public Vector3 LocalScale;

        public static TransformRestPose Capture(Transform transform)
        {
            return new TransformRestPose
            {
                LocalPosition = transform.localPosition,
                LocalRotation = transform.localRotation,
                LocalScale = transform.localScale,
            };
        }
    }
}
