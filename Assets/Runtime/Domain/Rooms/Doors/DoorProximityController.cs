using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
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

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private int numberOfOccupants;
        private ISignalBus subscribedBus;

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

            this.EnsureSubscribed();
        }

        private void Start()
        {
            this.EnsureSubscribed();
        }

        private void OnDisable()
        {
            if (this.HasOccupants)
            {
                this.numberOfOccupants = 0;
                this.PublishOccupancy(false);
            }

            this.subscribedBus?.Unsubscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
            this.subscribedBus?.Unsubscribe<DoorLockedSignal>(this.OnDoorLocked);
            this.subscribedBus = null;

            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnEntered;
                this.trigger.Exited -= this.OnExited;
            }
        }

        private ISignalBus ResolveBus()
        {
            return this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;
        }

        private void EnsureSubscribed()
        {
            if (this.subscribedBus != null)
            {
                return;
            }

            var bus = this.ResolveBus();
            if (bus == null)
            {
                return;
            }

            bus.Subscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
            bus.Subscribe<DoorLockedSignal>(this.OnDoorLocked);
            this.subscribedBus = bus;
        }

        private void OnDoorUnlocked(DoorUnlockedSignal signal)
        {
            if (this.door == null
                || !ReferenceEquals(signal.Target, this.door)
                || !this.HasOccupants)
            {
                return;
            }

            this.PublishOccupancy(true);
            _ = this.door.Open();
        }

        private void OnDoorLocked(DoorLockedSignal signal)
        {
            if (this.door == null
                || !ReferenceEquals(signal.Target, this.door)
                || !this.HasOccupants)
            {
                return;
            }

            this.PublishOccupancy(true);
        }

        private void PublishOccupancy(bool occupied)
        {
            if (this.door == null)
            {
                return;
            }

            this.ResolveBus()?.Publish(new DoorOccupancySignal
            {
                Target = this.door,
                Occupied = occupied,
            });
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

            // Do not match CharacterMovementController: enemies share it and must not open doors.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }

        private void OnEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            var wasEmpty = this.numberOfOccupants == 0;
            this.numberOfOccupants++;
            if (wasEmpty)
            {
                this.PublishOccupancy(true);
            }

            if (this.door != null && !this.door.IsLocked)
            {
                _ = this.door.Open();
            }
        }

        private void OnExited(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.numberOfOccupants = Mathf.Max(0, this.numberOfOccupants - 1);
            if (this.numberOfOccupants > 0)
            {
                return;
            }

            this.PublishOccupancy(false);
            if (this.door == null)
            {
                return;
            }

            _ = this.door.Close();
        }
    }
}
