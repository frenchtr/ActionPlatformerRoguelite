using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Owns one additive room scene.
    /// Clear criteria open the forward exit immediately. Entering this room (entrance trigger)
    /// is what seals the previous room's door behind the player permanently.
    /// Boss opens a forward exit into the relocated Hub; victory still fires from <see cref="Cleared"/>.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        [SerializeField]
        private RoomType roomType = RoomType.Horde;

        [SerializeField]
        private Transform entranceAnchor;

        [SerializeField]
        private Transform exitAnchor;

        [SerializeField]
        private RoomSeal entranceSeal;

        [SerializeField]
        private RoomSeal exitSeal;

        [SerializeField]
        private RoomEntranceTrigger entranceTrigger;

        [SerializeField]
        private RoomClearTarget[] clearTargets = Array.Empty<RoomClearTarget>();

        [SerializeField]
        private string roomId;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private IRoomClearCriteria criteria;
        private bool wasActivated;

        private ISignalBus Bus => this.signalBus;

        public RoomType RoomType => this.roomType;

        public RoomSealState State { get; private set; } = RoomSealState.Inactive;

        public Transform EntranceAnchor => this.entranceAnchor;

        public Transform ExitAnchor => this.exitAnchor;

        public RoomSeal EntranceSeal => this.entranceSeal;

        public RoomSeal ExitSeal => this.exitSeal;

        public bool HasForwardExit => RoomClearCriteriaFactory.HasForwardExit(this.roomType);

        public bool IsActivated => this.wasActivated;

        public event Action<RoomController> Cleared;

        public event Action<RoomController> PlayerEntered;

        /// <param name="sealEntrance">
        /// When false, leave the entrance open so the player can walk in from the Hub shell
        /// (first room). Later rooms seal the entrance after the player has walked in.
        /// </param>
        public void Activate(bool sealEntrance = true)
        {
            if (this.wasActivated)
            {
                return;
            }

            this.wasActivated = true;
            this.criteria = RoomClearCriteriaFactory.Create(this.roomType);
            this.BindClearTargets();
            this.criteria.Met += this.OnCriteriaMet;

            this.entranceSeal?.SetSealed(sealEntrance);
            if (this.HasForwardExit)
            {
                this.exitSeal?.SetSealed(true);
            }
            else
            {
                this.exitSeal?.SetSealed(true);
            }

            this.State = RoomSealState.Sealed;
            this.criteria.Activate();
        }

        /// <summary>
        /// Opens the entrance so the player can walk in from the previous room's open exit.
        /// </summary>
        public void OpenEntrance()
        {
            this.entranceSeal?.SetSealed(false);
            this.entranceTrigger?.SetArmed(true);
        }

        /// <summary>
        /// Seals the exit behind the player after they have entered the next room.
        /// </summary>
        public void SealExit()
        {
            this.exitSeal?.SetSealed(true);
        }

        public void ArmEntranceTrigger(bool armed)
        {
            this.entranceTrigger?.SetArmed(armed);
        }

        public void Configure(
            RoomType type,
            Transform entrance,
            Transform exit,
            RoomSeal entranceRoomSeal,
            RoomSeal exitRoomSeal,
            RoomEntranceTrigger trigger,
            RoomClearTarget[] targets)
        {
            this.roomType = type;
            this.entranceAnchor = entrance;
            this.exitAnchor = exit;
            this.entranceSeal = entranceRoomSeal;
            this.exitSeal = exitRoomSeal;
            this.entranceTrigger = trigger;
            this.clearTargets = targets ?? Array.Empty<RoomClearTarget>();
        }

        private void OnEnable()
        {
            if (this.entranceTrigger != null)
            {
                this.entranceTrigger.Crossed += this.OnEntranceTriggerCrossed;
            }
        }

        private void OnDisable()
        {
            if (this.entranceTrigger != null)
            {
                this.entranceTrigger.Crossed -= this.OnEntranceTriggerCrossed;
            }
        }

        private void OnDestroy()
        {
            if (this.criteria != null)
            {
                this.criteria.Met -= this.OnCriteriaMet;
                this.criteria.Dispose();
                this.criteria = null;
            }
        }

        private void BindClearTargets()
        {
            if (this.criteria is not KillTargetsClearCriteria killCriteria)
            {
                return;
            }

            for (var i = 0; i < this.clearTargets.Length; i++)
            {
                var target = this.clearTargets[i];
                if (target != null)
                {
                    target.Bind(killCriteria);
                }
            }
        }

        private void OnCriteriaMet()
        {
            if (this.State != RoomSealState.Sealed)
            {
                return;
            }

            this.State = RoomSealState.Cleared;
            this.OpenForwardExitIfAny();
            this.Bus?.Publish(new RoomClearedSignal
            {
                RoomId = string.IsNullOrEmpty(this.roomId) ? this.roomType.ToString() : this.roomId,
            });
            this.Cleared?.Invoke(this);
        }

        private void OpenForwardExitIfAny()
        {
            if (!this.HasForwardExit)
            {
                return;
            }

            // Door opens from clear criteria alone — no trigger involved.
            this.exitSeal?.SetSealed(false);
            this.State = RoomSealState.ExitOpen;
        }

        private void OnEntranceTriggerCrossed()
        {
            this.PlayerEntered?.Invoke(this);
        }
    }
}
