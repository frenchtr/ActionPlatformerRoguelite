using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments
{
    /// <summary>
    /// Spins a transform around an axis with PrimeTween.
    /// One cycle covers <see cref="speed"/> degrees per second across <see cref="tweenSettings"/> duration.
    /// </summary>
    public sealed class RotateTransform : MonoBehaviour
    {
        [Tooltip("Transform to spin. Uses this object when empty.")]
        [SerializeField]
        private Transform target;

        [Tooltip("World spins around the axis in world space. Local spins around the axis on the target.")]
        [SerializeField]
        private Space space = Space.Self;

        [Tooltip("Degrees per second. Negative values spin the other way.")]
        [SerializeField]
        private float speed = 90f;

        [Tooltip("Axis to spin around. Direction is used; length is ignored.")]
        [SerializeField]
        private Vector3 axis = Vector3.up;

        [Tooltip("Ease, cycles, and delays for one spin cycle. Cycles -1 loops forever. Incremental keeps the spin going; Restart and Yoyo return along the same axis.")]
        [SerializeField]
        private TweenSettings tweenSettings = new(1f, Ease.Linear, -1, CycleMode.Incremental);

        private Tween activeTween;

        private void OnEnable()
        {
            var spinning = this.target != null ? this.target : this.transform;
            var settings = this.tweenSettings;
            if (this.axis.sqrMagnitude <= Mathf.Epsilon
                || Mathf.Approximately(this.speed, 0f)
                || settings.duration <= 0f)
            {
                return;
            }

            var degrees = this.speed * settings.duration;
            var spinAxis = this.axis.normalized;
            var worldSpace = this.space == Space.World;
            var startRotation = worldSpace ? spinning.rotation : spinning.localRotation;

            this.activeTween = Tween.Custom(
                spinning,
                0f,
                degrees,
                settings,
                (_, angle) =>
                {
                    var step = Quaternion.AngleAxis(angle, spinAxis);
                    if (worldSpace)
                    {
                        spinning.rotation = step * startRotation;
                    }
                    else
                    {
                        spinning.localRotation = startRotation * step;
                    }
                });
        }

        private void OnDisable()
        {
            if (this.activeTween.isAlive)
            {
                this.activeTween.Stop();
            }
        }
    }
}
