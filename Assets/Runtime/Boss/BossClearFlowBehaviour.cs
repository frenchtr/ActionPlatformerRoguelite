using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Scene composition root for <see cref="BossClearFlow"/>.
    /// </summary>
    public sealed class BossClearFlowBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private string roomId = BossClearFlow.DefaultRoomId;

        private BossClearFlow flow;

        public BossClearFlow Flow => this.flow;

        private void Awake()
        {
            var identity = this.GetComponentInParent<IRoomIdentity>(true);
            if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
            {
                this.roomId = identity.RoomId;
            }
        }

        private void Start()
        {
            if (this.runEndTracker == null || this.runEndTracker.Tracker == null)
            {
                Debug.LogError("[BossClearFlow] Missing RunEndTracker.", this);
                return;
            }

            this.flow = new BossClearFlow(
                this.signalBus,
                this.runEndTracker.Tracker,
                this.roomId,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
        }

        private void OnDestroy()
        {
            this.flow?.Dispose();
        }
    }
}
