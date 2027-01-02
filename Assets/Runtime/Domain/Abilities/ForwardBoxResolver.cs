using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Overlap box along <see cref="AimData.Direction"/>. The trailing face sits on the
    /// owner so a body crossing the origin still connects. The leading face stays at
    /// the authored reach.
    /// </summary>
    public sealed class ForwardBoxResolver : MonoBehaviour, IAbilityTargetResolver
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private Vector3 hitboxSize = new(2f, 1.6f, 1.5f);

        [SerializeField]
        [Tooltip("Distance from the owner origin to the center of the authored box. The active volume always starts on the origin and keeps this box's forward edge.")]
        private float forwardOffset = 1.3f;

        [SerializeField]
        private float heightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool skipSelf = true;

        [SerializeField]
        private bool drawHitboxGizmo = true;

        public readonly struct HitVolume
        {
            public HitVolume(Vector3 center, Vector3 size)
            {
                this.Center = center;
                this.Size = size;
            }

            public Vector3 Center { get; }

            public Vector3 Size { get; }
        }

        public Vector3 HitboxSize
        {
            get => this.hitboxSize;
            set => this.hitboxSize = value;
        }

        public float ForwardOffset
        {
            get => this.forwardOffset;
            set => this.forwardOffset = Mathf.Max(0f, value);
        }

        public float HeightOffset
        {
            get => this.heightOffset;
            set => this.heightOffset = value;
        }

        public LayerMask HitMask
        {
            get => this.hitMask;
            set => this.hitMask = value;
        }

        public bool DrawHitboxGizmo
        {
            get => this.drawHitboxGizmo;
            set => this.drawHitboxGizmo = value;
        }

        public void AddHitboxSize(float additive)
        {
            if (additive == 0f)
            {
                return;
            }

            this.hitboxSize.x = Mathf.Max(0f, this.hitboxSize.x + additive);
            this.hitboxSize.y = Mathf.Max(0f, this.hitboxSize.y + additive);
        }

        public void AddForwardReach(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.forwardOffset = Mathf.Max(0f, this.forwardOffset + amount);
        }

        /// <summary>
        /// Active box. The trailing face sits on the owner origin. The leading face
        /// stays where the authored box already reached.
        /// </summary>
        public static HitVolume ResolveHitVolume(
            Vector3 rootPosition,
            float facingSign,
            float heightOffset,
            Vector3 hitboxSize,
            float forwardOffset)
        {
            var facing = facingSign < 0f ? -1f : 1f;
            var halfX = Mathf.Max(0f, hitboxSize.x) * 0.5f;
            var leadingEdge = Mathf.Max(0f, forwardOffset + halfX);
            var size = hitboxSize;
            size.x = leadingEdge;
            var center = rootPosition
                + (Vector3.up * heightOffset)
                + (Vector3.right * facing * leadingEdge * 0.5f);
            return new HitVolume(center, size);
        }

        public HitVolume ResolveVolume(Vector3 rootPosition, float facingSign)
        {
            return ResolveHitVolume(
                rootPosition,
                facingSign,
                this.heightOffset,
                this.hitboxSize,
                this.forwardOffset);
        }

        public void Resolve(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Targets.Clear();
            var owner = context.Owner;
            if (owner == null)
            {
                return;
            }

            var facing = context.AimData.Direction.x < 0f ? -1f : 1f;
            var reach = this.forwardOffset;
            var scaling = AbilityScaling.Find(this);
            if (scaling != null)
            {
                reach = scaling.ResolveRadius(owner, this.forwardOffset);
            }

            var volume = ResolveHitVolume(
                owner.transform.position,
                facing,
                this.heightOffset,
                this.hitboxSize,
                reach);
            var hitCount = Physics.OverlapBoxNonAlloc(
                volume.Center,
                volume.Size * 0.5f,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            IHasHealth self = null;
            if (this.skipSelf)
            {
                self = owner.GetComponent<IHasHealth>()
                    ?? owner.GetComponentInParent<IHasHealth>();
            }

            var seen = new HashSet<IHasHealth>();
            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null
                    || !seen.Add(target)
                    || (self != null && ReferenceEquals(target, self))
                    || context.ExcludedTargets.Contains(target))
                {
                    continue;
                }

                context.Targets.Add(target);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            var facing = 1f;
            var root = this.transform.root != null ? this.transform.root : this.transform;
            foreach (Transform child in root)
            {
                if (child.name != "GFX")
                {
                    continue;
                }

                facing = child.localScale.x < 0f ? -1f : 1f;
                break;
            }

            var volume = this.ResolveVolume(root.position, facing);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
            Gizmos.DrawCube(volume.Center, volume.Size);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(volume.Center, volume.Size);
        }
    }
}
