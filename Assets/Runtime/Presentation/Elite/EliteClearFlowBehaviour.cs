using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Elite;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Elite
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

        private EliteClearFlow flow;

        public EliteClearFlow Flow => this.flow;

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
                Debug.LogError("[EliteClearFlow] Missing RunEndTracker.", this);
                return;
            }

            this.flow = new EliteClearFlow(
                this.signalBus,
                this.runEndTracker.Tracker,
                this.PushEliteOfferingOrWarn,
                this.roomId,
                waitForVictoryFanfare: true);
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
