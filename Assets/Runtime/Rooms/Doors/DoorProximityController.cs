using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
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
            this.subscribedBus?.Unsubscribe<DoorUnlockedSignal>(this.OnDoorUnlocked);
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
                : (GameplaySceneContext.TryGet(out var ctx) ? ctx.SignalBus : null);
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
            this.subscribedBus = bus;
        }

        private void OnDoorUnlocked(DoorUnlockedSignal signal)
        {
            if (this.door != null
                && ReferenceEquals(signal.Target, this.door)
                && this.HasOccupants)
            {
                _ = this.door.Open();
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

            // Do not match CharacterMovementController: enemies share it and must not open doors.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }

        private void OnEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.numberOfOccupants++;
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
            if (this.door == null || this.numberOfOccupants > 0)
            {
                return;
            }

            _ = this.door.Close();
        }
    }
}
