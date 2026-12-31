using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Picks the nearest living enemy on the player's facing side and inside the camera view.
    /// A small viewport margin lets a foe that is just leaving the frame still be hooked.
    /// </summary>
    public sealed class GrappleTargetResolver : MonoBehaviour, IAbilityTargetResolver
    {
        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        [Tooltip("Viewport margin that still counts as on screen for targeting.")]
        private float screenEdgeMargin = 0.12f;

        [SerializeField]
        private float heightOffset = 1f;

        [SerializeField]
        private bool skipSelf = true;

        private Camera viewCamera;

        public LayerMask HitMask
        {
            get => this.hitMask;
            set => this.hitMask = value;
        }

        public float ScreenEdgeMargin
        {
            get => this.screenEdgeMargin;
            set => this.screenEdgeMargin = Mathf.Max(0f, value);
        }

        public float HeightOffset
        {
            get => this.heightOffset;
            set => this.heightOffset = value;
        }

        public bool SkipSelf
        {
            get => this.skipSelf;
            set => this.skipSelf = value;
        }

        /// <summary>
        /// Camera used for the on-screen test. Falls back to <see cref="Camera.main"/> when unset.
        /// </summary>
        public Camera ViewCamera
        {
            get => this.viewCamera != null ? this.viewCamera : Camera.main;
            set => this.viewCamera = value;
        }

        public void Resolve(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Targets.Clear();
            var aim = context.AimData;
            aim.LockedTarget = null;
            context.AimData = aim;

            var owner = context.Owner;
            if (owner == null)
            {
                return;
            }

            var facing = context.AimData.Direction.x < 0f ? -1f : 1f;
            var origin = owner.transform.position;
            var camera = this.ViewCamera;
            var margin = Mathf.Max(0f, this.screenEdgeMargin);

            IHasHealth self = null;
            if (this.skipSelf)
            {
                self = owner.GetComponent<IHasHealth>()
                    ?? owner.GetComponentInParent<IHasHealth>();
            }

            IHasHealth best = null;
            var bestDistance = float.MaxValue;
            var candidates = Object.FindObjectsByType<HealthBehaviour>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < candidates.Length; i++)
            {
                var health = candidates[i];
                if (health == null
                    || health.Health == null
                    || health.Health.IsDead
                    || health.Health.Current.Value <= 0f)
                {
                    continue;
                }

                IHasHealth candidate = health;
                if ((self != null && ReferenceEquals(candidate, self))
                    || context.ExcludedTargets.Contains(candidate)
                    || health.transform.IsChildOf(owner.transform))
                {
                    continue;
                }

                if ((this.hitMask.value & (1 << health.gameObject.layer)) == 0)
                {
                    continue;
                }

                var position = health.transform.position;
                if ((position.x - origin.x) * facing < 0f)
                {
                    continue;
                }

                if (camera != null)
                {
                    var viewport = camera.WorldToViewportPoint(position);
                    if (viewport.z <= 0f
                        || viewport.x < -margin
                        || viewport.x > 1f + margin
                        || viewport.y < -margin
                        || viewport.y > 1f + margin)
                    {
                        continue;
                    }
                }

                var dx = position.x - origin.x;
                var dy = position.y - origin.y;
                var distance = (dx * dx) + (dy * dy);
                if (distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                best = candidate;
            }

            if (best == null)
            {
                return;
            }

            context.Targets.Add(best);
            aim = context.AimData;
            aim.LockedTarget = best;
            context.AimData = aim;
        }
    }
}
