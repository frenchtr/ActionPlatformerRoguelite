using System;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Smoothly pans a camera while preserving its authored angle and offset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmoothFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField] private Vector3 offset = new Vector3(0.0f, 38.0f, -34.0f);
        [SerializeField, Min(0.01f)] private float smoothTime = 0.25f;
        [SerializeField, Min(0.0f)] private float maximumSpeed = 100.0f;

        private Vector3 followVelocity;

        /// <summary>
        /// Assigns the follow target and world-space camera offset.
        /// </summary>
        public void Configure(Transform followTarget, Vector3 followOffset)
        {
            if (followTarget == null)
                throw new ArgumentNullException(nameof(followTarget));
            target = followTarget;
            offset = followOffset;
        }

        private void Start()
        {
            target = RequiredReference.Alive(target, this, nameof(target));
            SnapToTarget();
        }

        private void LateUpdate()
        {
            Vector3 targetPosition = target.position + offset;
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPosition,
                ref followVelocity,
                smoothTime,
                maximumSpeed,
                Time.deltaTime);
        }

        [ContextMenu("Snap To Target")]
        private void SnapToTarget()
        {
            transform.position = target.position + offset;
            followVelocity = Vector3.zero;
        }
    }
}
