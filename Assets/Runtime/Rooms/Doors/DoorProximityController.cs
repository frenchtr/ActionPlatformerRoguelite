using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Opens/closes a <see cref="Door"/> from a proximity <see cref="Trigger"/>.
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

        private int numberOfOccupants;

        public Door Door => this.door;

        public bool HasOccupants => this.numberOfOccupants > 0;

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
        }

        private void OnDisable()
        {
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnEntered;
                this.trigger.Exited -= this.OnExited;
            }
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

        private void OnEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.numberOfOccupants++;
            if (this.door == null)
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

            this.numberOfOccupants = Mathf.Max(0, this.numberOfOccupants - 1);
            if (this.door == null || this.numberOfOccupants > 0)
            {
                return;
            }

            _ = this.door.Close();
        }
    }
}
