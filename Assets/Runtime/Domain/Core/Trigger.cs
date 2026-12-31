using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Core
{
    /// <summary>
    /// Trigger volume that reports enter, stay, and exit events.
    /// Uses physics overlap polling to support colliders without Rigidbody components.
    /// </summary>
    public class Trigger : MonoBehaviour
    {
        [SerializeField]
        private UnityEvent<Collider> entered;

        [SerializeField]
        private UnityEvent<Collider> stayed;

        [SerializeField]
        private UnityEvent<Collider> exited;

        private const int InitialOverlapCapacity = 64;

        public event Action<Collider> Entered;
        public event Action<Collider> Stayed;
        public event Action<Collider> Exited;

        private readonly HashSet<Collider> inside = new();
        private readonly HashSet<Collider> overlapping = new();
        private readonly List<Collider> exitedColliders = new();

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
            this.EnsureCollider();
            if (this.triggerCollider == null)
            {
                return;
            }

            this.RefreshOverlaps();
            this.DispatchExits();
        }

        /// <summary>
        /// True when the specified collider currently overlaps this volume.
        /// </summary>
        public bool IsOverlapping(Collider collider)
        {
            return collider != null &&
                   (this.inside.Contains(collider) || this.QueryOverlaps(collider));
        }

        /// <summary>
        /// True when any collider currently overlaps this volume.
        /// </summary>
        public bool HasAnyOverlap()
        {
            return this.inside.Count > 0 || this.QueryOverlaps();
        }

        private void RefreshOverlaps()
        {
            this.overlapping.Clear();

            var hitCount = this.GetOverlapCount();

            for (var i = 0; i < hitCount; i++)
            {
                var collider = this.overlapBuffer[i];

                if (collider == null || collider == this.triggerCollider)
                {
                    continue;
                }

                this.overlapping.Add(collider);

                if (this.inside.Add(collider))
                {
                    this.Entered?.Invoke(collider);
                    this.entered?.Invoke(collider);
                }
                else
                {
                    this.Stayed?.Invoke(collider);
                    this.stayed?.Invoke(collider);
                }
            }
        }

        private void DispatchExits()
        {
            this.exitedColliders.Clear();

            foreach (var collider in this.inside)
            {
                if (collider == null || !this.overlapping.Contains(collider))
                {
                    this.exitedColliders.Add(collider);
                }
            }

            foreach (var collider in this.exitedColliders)
            {
                this.inside.Remove(collider);

                if (collider == null)
                {
                    continue;
                }

                this.Exited?.Invoke(collider);
                this.exited?.Invoke(collider);
            }
        }

        private bool QueryOverlaps(Collider collider)
        {
            this.EnsureCollider();
            if (this.triggerCollider == null)
            {
                return false;
            }

            var hitCount = this.GetOverlapCount();

            for (var i = 0; i < hitCount; i++)
            {
                if (this.overlapBuffer[i] == collider)
                {
                    return true;
                }
            }

            return false;
        }

        private bool QueryOverlaps()
        {
            this.EnsureCollider();
            if (this.triggerCollider == null)
            {
                return false;
            }

            return this.GetOverlapCount() > 0;
        }

        private void EnsureCollider()
        {
            if (this.triggerCollider != null)
            {
                return;
            }

            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }
        }

        private int GetOverlapCount()
        {
            while (true)
            {
                var hitCount = this.GetOverlapCount(this.overlapBuffer);

                if (hitCount < this.overlapBuffer.Length)
                {
                    return hitCount;
                }

                Array.Resize(ref this.overlapBuffer, this.overlapBuffer.Length * 2);
            }
        }

        private int GetOverlapCount(Collider[] buffer)
        {
            if (this.triggerCollider is BoxCollider box)
            {
                var center = this.transform.TransformPoint(box.center);
                var scale = this.transform.lossyScale;
                var halfExtents = Vector3.Scale(
                    box.size * 0.5f,
                    new Vector3(
                        Mathf.Abs(scale.x),
                        Mathf.Abs(scale.y),
                        Mathf.Abs(scale.z)));

                return Physics.OverlapBoxNonAlloc(
                    center,
                    halfExtents,
                    buffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            if (this.triggerCollider is SphereCollider sphere)
            {
                var center = this.transform.TransformPoint(sphere.center);
                var radius = sphere.radius * MaxAbsAxis(this.transform.lossyScale);

                return Physics.OverlapSphereNonAlloc(
                    center,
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

        private static float MaxAbsAxis(Vector3 value)
        {
            return Mathf.Max(
                Mathf.Abs(value.x),
                Mathf.Abs(value.y),
                Mathf.Abs(value.z));
        }
    }
}
