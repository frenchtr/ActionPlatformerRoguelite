using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Fires once when a player enters the exit volume while the room exit is open.
    /// Uses Unity trigger callbacks. The player needs a kinematic Rigidbody (as in KCC's
    /// ExampleCharacter) so static trigger volumes receive those callbacks.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoomExitTrigger : MonoBehaviour
    {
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

        private void OnTriggerEnter(Collider other)
        {
            this.TryFire(other);
        }

        private void OnTriggerStay(Collider other)
        {
            // Covers arming the exit while the player is already overlapping the volume.
            this.TryFire(other);
        }

        private void TryFire(Collider other)
        {
            if (!this.wasArmed || this.wasFired || !this.IsPlayer(other))
            {
                return;
            }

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
