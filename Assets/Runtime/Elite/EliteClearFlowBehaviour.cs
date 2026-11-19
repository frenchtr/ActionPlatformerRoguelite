using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Scene composition root for <see cref="EliteClearFlow"/>.
    /// </summary>
    public sealed class EliteClearFlowBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private string roomId = EliteEncounterDirector.DefaultRoomId;

        [SerializeField]
        private ApplicationService applicationService;

        private EliteClearFlow flow;

        public EliteClearFlow Flow => this.flow;

        private void Awake()
        {
            if (string.IsNullOrEmpty(this.roomId) || this.roomId == EliteEncounterDirector.DefaultRoomId)
            {
                var identity = this.GetComponentInParent<IRoomIdentity>(true);
                if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
                {
                    this.roomId = identity.RoomId;
                }
            }

            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.uiService == null)
            {
                this.uiService = this.applicationService?.UIService as UIService;
            }
        }

        private void Start()
        {
            if (this.runEndTracker == null || this.runEndTracker.Tracker == null)
            {
                Debug.LogError("[EliteClearFlow] Missing RunEndTracker.", this);
                return;
            }

            this.flow = new EliteClearFlow(
                this.signalBus,
                this.runEndTracker.Tracker,
                this.PushEliteOfferingOrWarn,
                this.roomId);
        }

        private void OnDestroy()
        {
            this.flow?.Dispose();
        }

        private void PushEliteOfferingOrWarn()
        {
            if (this.uiService != null && this.uiService.PushEliteOffering())
            {
                return;
            }

            Debug.LogWarning("[EliteClearFlow] Elite offering UI unavailable; continuing without draft.", this);
        }
    }
}
