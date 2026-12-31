using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite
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
        private RunUiCoordinator offerings;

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
            var owner = this.ResolveOfferings();
            if (owner != null && owner.EarnHand(OfferingHandKind.Elite))
            {
                return;
            }

            Debug.LogWarning("[EliteClearFlow] Elite offering UI unavailable; continuing without draft.", this);
        }

        private IOfferings ResolveOfferings()
        {
            if (this.offerings != null)
            {
                return this.offerings;
            }

            this.offerings = Object.FindAnyObjectByType<RunUiCoordinator>(FindObjectsInactive.Include);
            return this.offerings;
        }
    }
}
