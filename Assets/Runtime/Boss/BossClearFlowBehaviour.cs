using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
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
        private UIService uiService;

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
                this.TryPushBossOffering,
                this.roomId,
                waitForDeathCelebration: true,
                pushEndlessPrompt: this.TryPushEndlessPrompt,
                onEndlessContinued: this.RequestEndlessSegment);
        }

        private void OnDestroy()
        {
            this.flow?.Dispose();
        }

        private bool TryPushBossOffering()
        {
            if (this.uiService != null && this.uiService.PushBossOffering())
            {
                return true;
            }

            Debug.LogWarning("[BossClearFlow] Boss offering UI unavailable.", this);
            return false;
        }

        private bool TryPushEndlessPrompt()
        {
            if (this.uiService != null && this.uiService.PushEndlessContinue())
            {
                return true;
            }

            Debug.LogWarning("[BossClearFlow] Endless prompt unavailable; ending as Victory.", this);
            return false;
        }

        private void RequestEndlessSegment()
        {
            var controller = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                Debug.LogError("[BossClearFlow] RunController missing; endless segment was not appended.", this);
                return;
            }

            _ = controller.ContinueEndlessAsync();
        }
    }
}
