using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core
{
    /// <summary>
    /// Trigger volume that reports enter/stay/exit.
    /// Uses physics overlap polling so Kinematic Character Controller capsules
    /// (no Rigidbody) still register — <see cref="OnTriggerEnter"/> alone does not.
    /// </summary>
    public class Trigger : MonoBehaviour
    {
        private const int InitialOverlapCapacity = 64;

        public event Action<Collider> Entered;

        public event Action<Collider> Stayed;

        public event Action<Collider> Exited;

        private readonly HashSet<Collider> inside = new();
        private readonly HashSet<Collider> seenThisFrame = new();
        private readonly List<Collider> scratchRemove = new();
        private Collider triggerCollider;
        private Collider[] overlapBuffer = new Collider[InitialOverlapCapacity];

        private void Reset()
        {
            if (!this.TryGetComponent(out Collider col))
            {
                col = this.gameObject.AddComponent<BoxCollider>();
            }

            col.isTrigger = true;
        }

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }
        }

        private void FixedUpdate()
        {
            if (this.triggerCollider == null)
            {
                return;
            }

            var hitCount = this.OverlapAll();
            this.seenThisFrame.Clear();

            for (var i = 0; i < hitCount; i++)
            {
                var hit = this.overlapBuffer[i];
                if (hit == null || hit == this.triggerCollider)
                {
                    continue;
                }

                this.seenThisFrame.Add(hit);
                if (this.inside.Add(hit))
                {
                    this.Entered?.Invoke(hit);
                }
                else
                {
                    this.Stayed?.Invoke(hit);
                }
            }

            this.scratchRemove.Clear();
            foreach (var col in this.inside)
            {
                if (col == null || !this.seenThisFrame.Contains(col))
                {
                    this.scratchRemove.Add(col);
                }
            }

            for (var i = 0; i < this.scratchRemove.Count; i++)
            {
                var col = this.scratchRemove[i];
                this.inside.Remove(col);
                if (col != null)
                {
                    this.Exited?.Invoke(col);
                }
            }
        }

        /// <summary>
        /// True when <paramref name="collider"/> is currently inside this volume
        /// (or was seen on the latest FixedUpdate poll).
        /// </summary>
        public bool IsOverlapping(Collider collider)
        {
            if (collider == null)
            {
                return false;
            }

            if (this.inside.Contains(collider))
            {
                return true;
            }

            if (this.triggerCollider == null)
            {
                this.triggerCollider = this.GetComponent<Collider>();
            }

            if (this.triggerCollider == null)
            {
                return false;
            }

            var hitCount = this.OverlapAll();
            for (var i = 0; i < hitCount; i++)
            {
                if (this.overlapBuffer[i] == collider)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when any collider currently overlaps this volume.</summary>
        public bool HasAnyOverlap()
        {
            if (this.inside.Count > 0)
            {
                return true;
            }

            if (this.triggerCollider == null)
            {
                this.triggerCollider = this.GetComponent<Collider>();
            }

            if (this.triggerCollider == null)
            {
                return false;
            }

            var hitCount = this.OverlapAll();
            for (var i = 0; i < hitCount; i++)
            {
                var hit = this.overlapBuffer[i];
                if (hit != null && hit != this.triggerCollider)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Fills <see cref="overlapBuffer"/> with every overlap, growing the buffer when a
        /// dense volume (Synty kitbash props) would truncate a fixed NonAlloc array.
        /// </summary>
        private int OverlapAll()
        {
            while (true)
            {
                var hitCount = this.Overlap(this.overlapBuffer);
                if (hitCount < this.overlapBuffer.Length)
                {
                    return hitCount;
                }

                var grown = new Collider[this.overlapBuffer.Length * 2];
                this.overlapBuffer = grown;
            }
        }

        private int Overlap(Collider[] buffer)
        {
            if (this.triggerCollider is BoxCollider box)
            {
                var worldCenter = this.transform.TransformPoint(box.center);
                var lossyScale = this.transform.lossyScale;
                var absScale = new Vector3(
                    Mathf.Abs(lossyScale.x),
                    Mathf.Abs(lossyScale.y),
                    Mathf.Abs(lossyScale.z));
                var halfExtents = Vector3.Scale(box.size * 0.5f, absScale);
                return Physics.OverlapBoxNonAlloc(
                    worldCenter,
                    halfExtents,
                    buffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            if (this.triggerCollider is SphereCollider sphere)
            {
                var worldCenter = this.transform.TransformPoint(sphere.center);
                var radius = sphere.radius * MaxAbsAxis(this.transform.lossyScale);
                return Physics.OverlapSphereNonAlloc(
                    worldCenter,
                    radius,
                    buffer,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            var bounds = this.triggerCollider.bounds;
            return Physics.OverlapBoxNonAlloc(
                bounds.center,
                bounds.extents,
                buffer,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Collide);
        }

        private static float MaxAbsAxis(Vector3 v) =>
            Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
