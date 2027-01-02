using System;
using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class OpenOnTriggerBehaviour : MonoBehaviour
    {
        [SerializeField]
        private Trigger trigger;

        [SerializeField]
        private string playerTag = "Player";

        private IOpenable openable;
        private int occupantCount;
        private bool isSubscribed;
        private bool isLocked;
        private BoxCollider lockBlocker;

        public bool IsLocked => this.isLocked;

        public bool HasOccupants => this.occupantCount > 0;

        /// <summary>
        /// A locked door stays shut and blocks the doorway. Unlocking restores proximity open/close.
        /// If the player is already in the trigger, unlock opens the door; occupancy will not fire again.
        /// </summary>
        public void SetLocked(bool locked)
        {
            this.isLocked = locked;
            var blocker = this.EnsureBlocker();
            blocker.enabled = locked;
            if (locked)
            {
                this.openable?.Close().Forget();
                return;
            }

            if (this.occupantCount > 0)
            {
                this.openable?.Open().Forget();
            }
        }

        public void Initialize(IOpenable openable)
        {
            this.openable = openable
                ?? throw new ArgumentNullException(nameof(openable));

            if (this.trigger == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(OpenOnTriggerBehaviour)} requires a {nameof(Trigger)}.");
            }

            if (this.isSubscribed)
            {
                return;
            }

            this.trigger.Entered += this.OnEntered;
            this.trigger.Exited += this.OnExited;
            this.isSubscribed = true;
        }

        public void Dispose()
        {
            if (this.trigger != null && this.isSubscribed)
            {
                this.trigger.Entered -= this.OnEntered;
                this.trigger.Exited -= this.OnExited;
            }

            this.isSubscribed = false;
            this.occupantCount = 0;
        }

        private void OnDestroy()
        {
            this.Dispose();
        }

        private void OnEntered(Collider collider)
        {
            if (!this.IsPlayer(collider))
            {
                return;
            }

            var wasEmpty = this.occupantCount == 0;
            this.occupantCount++;
            if (wasEmpty)
            {
                this.PublishOccupancy(true);
            }

            if (!wasEmpty || this.isLocked)
            {
                return;
            }

            this.openable.Open().Forget();
        }

        private void OnExited(Collider collider)
        {
            if (!this.IsPlayer(collider))
            {
                return;
            }

            this.occupantCount = Mathf.Max(0, this.occupantCount - 1);
            if (this.occupantCount > 0)
            {
                return;
            }

            this.PublishOccupancy(false);
            this.openable.Close().Forget();
        }

        private void PublishOccupancy(bool occupied)
        {
            var bus = TravisRFrench.ActionPlatformerRoguelite.Core.Signals.SignalBusAccess.Current;
            bus?.Publish(new TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors.DoorOccupancySignal
            {
                Target = this,
                Occupied = occupied,
            });
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(this.playerTag)
                && (other.CompareTag(this.playerTag) || other.transform.root.CompareTag(this.playerTag)))
            {
                return true;
            }

            // Enemies share CharacterMovementController, so only the player input source counts.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }

        private BoxCollider EnsureBlocker()
        {
            if (this.lockBlocker != null)
            {
                return this.lockBlocker;
            }

            var existing = this.transform.Find("LockBlocker");
            if (existing != null)
            {
                this.lockBlocker = existing.GetComponent<BoxCollider>();
            }

            if (this.lockBlocker == null)
            {
                var child = new GameObject("LockBlocker");
                child.transform.SetParent(this.transform, false);
                this.lockBlocker = child.AddComponent<BoxCollider>();
                // Door yaw is ±90, so local Z is the chain axis. Keep the slab thin on that axis.
                this.lockBlocker.size = new Vector3(4f, 5f, 0.5f);
                this.lockBlocker.center = new Vector3(0f, 2.5f, 0f);
            }

            this.lockBlocker.isTrigger = false;
            return this.lockBlocker;
        }
    }
}
