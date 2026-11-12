using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Opens/closes a <see cref="Door"/> from a proximity <see cref="Trigger"/>.
    /// Suspend while a room holds the door open; resume to return to occupancy-driven motion.
    /// </summary>
    public class DoorProximityController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private Door door;

        [SerializeField]
        private Trigger trigger;

        [SerializeField]
        private string playerTag = "Player";

        private int occupants;
        private bool suspended;

        public Door Door => this.door;

        public bool IsSuspended => this.suspended;

        public bool HasOccupants => this.occupants > 0;

        /// <summary>Ignore proximity until <see cref="Resume"/> (e.g. room-clear hold-open).</summary>
        public void Suspend()
        {
            this.suspended = true;
        }

        /// <summary>Return to proximity control and sync to current occupancy.</summary>
        public void Resume()
        {
            this.suspended = false;
            this.SyncToOccupancy();
        }

        public void SyncToOccupancy()
        {
            if (this.door == null || this.suspended || this.door.IsLocked)
            {
                return;
            }

            if (this.occupants > 0)
            {
                _ = this.door.Open();
            }
            else
            {
                _ = this.door.Close();
            }
        }

        private void Awake()
        {
            if (this.door == null)
            {
                this.door = this.GetComponent<Door>();
                if (this.door == null)
                {
                    this.door = this.GetComponentInParent<Door>();
                }
            }

            if (this.trigger == null)
            {
                this.trigger = this.GetComponent<Trigger>();
                if (this.trigger == null)
                {
                    this.trigger = this.GetComponentInChildren<Trigger>(true);
                }
            }
        }

        private void OnEnable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered += this.OnEntered;
                this.trigger.Exited += this.OnExited;
            }

            if (this.door != null)
            {
                this.door.Unlocked += this.OnDoorUnlocked;
            }
        }

        private void OnDisable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnEntered;
                this.trigger.Exited -= this.OnExited;
            }

            if (this.door != null)
            {
                this.door.Unlocked -= this.OnDoorUnlocked;
            }
        }

        private void OnDoorUnlocked()
        {
            this.SyncToOccupancy();
        }

        private void OnEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.occupants++;
            if (this.suspended || this.door == null || this.door.IsLocked)
            {
                return;
            }

            _ = this.door.Open();
        }

        private void OnExited(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.occupants = Mathf.Max(0, this.occupants - 1);
            if (this.suspended || this.door == null || this.door.IsLocked || this.occupants > 0)
            {
                return;
            }

            _ = this.door.Close();
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            // Overlaps usually hit the KCC capsule child, which may be untagged.
            if (!string.IsNullOrEmpty(this.playerTag)
                && (other.CompareTag(this.playerTag) || other.transform.root.CompareTag(this.playerTag)))
            {
                return true;
            }

            return other.GetComponentInParent<PlayerCharacterInput>() != null
                   || other.GetComponentInParent<CharacterMovementController>() != null;
        }
    }
}
