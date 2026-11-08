using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Fires once when a player enters the exit volume while the room exit is open.
    /// Uses overlap polling so Kinematic Character Controller players are detected reliably.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoomExitTrigger : MonoBehaviour
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private string playerTag = "Player";

        private Collider triggerCollider;
        private bool wasArmed;
        private bool wasFired;

        public event Action Crossed;

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }
        }

        public void SetArmed(bool armed)
        {
            this.wasArmed = armed;
            if (!armed)
            {
                this.wasFired = false;
            }
        }

        private void FixedUpdate()
        {
            if (!this.wasArmed || this.wasFired || this.triggerCollider == null)
            {
                return;
            }

            if (this.OverlapsPlayer())
            {
                this.Fire();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!this.wasArmed || this.wasFired || !this.IsPlayer(other))
            {
                return;
            }

            this.Fire();
        }

        private bool OverlapsPlayer()
        {
            var box = this.triggerCollider as BoxCollider;
            int hitCount;
            if (box != null)
            {
                var worldCenter = this.transform.TransformPoint(box.center);
                var halfExtents = Vector3.Scale(box.size * 0.5f, this.transform.lossyScale);
                hitCount = Physics.OverlapBoxNonAlloc(
                    worldCenter,
                    halfExtents,
                    OverlapBuffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }
            else
            {
                hitCount = Physics.OverlapSphereNonAlloc(
                    this.triggerCollider.bounds.center,
                    this.triggerCollider.bounds.extents.magnitude,
                    OverlapBuffer,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hitCount; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit != null && this.IsPlayer(hit))
                {
                    return true;
                }
            }

            return false;
        }

        private void Fire()
        {
            this.wasFired = true;
            this.Crossed?.Invoke();
        }

        private bool IsPlayer(Collider other)
        {
            if (!string.IsNullOrEmpty(this.playerTag) && other.CompareTag(this.playerTag))
            {
                return true;
            }

            return other.GetComponentInParent<PlayerCharacterInput>() != null
                   || other.GetComponentInParent<CharacterMovementController>() != null;
        }
    }
}
