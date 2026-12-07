using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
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
                this.roomId,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true,
                pushBossOffering: this.TryPushBossOffering,
                pushScriptedSummary: this.TryPushScriptedSummary,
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

            Debug.LogWarning("[BossClearFlow] Boss offering UI unavailable; staying in the run.", this);
            return false;
        }

        private bool TryPushScriptedSummary(RunSummaryData summary)
        {
            var screen = Object.FindAnyObjectByType<RunSummaryScreen>(FindObjectsInactive.Include);
            if (screen != null && screen.TryShowScriptedBossChoice(summary))
            {
                return true;
            }

            Debug.LogWarning("[BossClearFlow] Run summary unavailable; ending as Victory.", this);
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
