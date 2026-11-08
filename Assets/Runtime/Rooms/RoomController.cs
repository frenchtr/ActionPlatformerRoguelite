using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Owns one additive room scene: seal on activate, clear via criteria, open forward exit.
    /// Boss rooms have no forward exit — clear ends the run via <see cref="Cleared"/>.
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
        private RoomExitTrigger exitTrigger;

        [SerializeField]
        private RoomClearTarget[] clearTargets = Array.Empty<RoomClearTarget>();

        [SerializeField]
        private WaveEncounterClearTarget[] waveClearTargets = Array.Empty<WaveEncounterClearTarget>();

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

        public bool HasForwardExit => RoomClearCriteriaFactory.HasForwardExit(this.roomType);

        public event Action<RoomController> Cleared;

        public event Action<RoomController> ExitCrossed;

        /// <param name="sealEntrance">
        /// When false, leave the entrance open so the player can walk in from the Hub shell
        /// (first room). Later rooms keep the entrance sealed after the player is placed inside.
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
                this.exitTrigger?.SetArmed(false);
            }
            else if (this.exitSeal != null)
            {
                this.exitSeal.SetSealed(true);
            }

            this.State = RoomSealState.Sealed;
            this.criteria.Activate();
        }

        public void Configure(
            RoomType type,
            Transform entrance,
            Transform exit,
            RoomSeal entranceRoomSeal,
            RoomSeal exitRoomSeal,
            RoomExitTrigger trigger,
            RoomClearTarget[] targets,
            WaveEncounterClearTarget[] waveTargets = null)
        {
            this.roomType = type;
            this.entranceAnchor = entrance;
            this.exitAnchor = exit;
            this.entranceSeal = entranceRoomSeal;
            this.exitSeal = exitRoomSeal;
            this.exitTrigger = trigger;
            this.clearTargets = targets ?? Array.Empty<RoomClearTarget>();
            this.waveClearTargets = waveTargets ?? Array.Empty<WaveEncounterClearTarget>();
        }

        private void OnEnable()
        {
            if (this.exitTrigger != null)
            {
                this.exitTrigger.Crossed += this.OnExitTriggerCrossed;
            }
        }

        private void OnDisable()
        {
            if (this.exitTrigger != null)
            {
                this.exitTrigger.Crossed -= this.OnExitTriggerCrossed;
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

            for (var i = 0; i < this.waveClearTargets.Length; i++)
            {
                var waveTarget = this.waveClearTargets[i];
                if (waveTarget != null)
                {
                    waveTarget.Bind(killCriteria);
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

            this.exitSeal?.SetSealed(false);
            this.exitTrigger?.SetArmed(true);
            this.State = RoomSealState.ExitOpen;
        }

        private void OnExitTriggerCrossed()
        {
            if (this.State != RoomSealState.ExitOpen)
            {
                return;
            }

            this.ExitCrossed?.Invoke(this);
        }
    }
}
