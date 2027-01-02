using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Horde;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Horde
{
    /// <summary>
    /// Scene composition root for <see cref="HordeClearFlow"/>.
    /// </summary>
    public sealed class HordeClearFlowBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private RunUiCoordinator offerings;

        private HordeClearFlow flow;

        public HordeClearFlow Flow => this.flow;

        private void Start()
        {
            if (this.runEndTracker == null || this.runEndTracker.Tracker == null)
            {
                Debug.LogError("[HordeClearFlow] Missing RunEndTracker.", this);
                return;
            }

            this.flow = new HordeClearFlow(
                this.signalBus,
                this.runEndTracker.Tracker,
                this.PushHordeOfferingOrWarn);
        }

        private void OnDestroy()
        {
            this.flow?.Dispose();
        }

        private void PushHordeOfferingOrWarn()
        {
            var owner = this.ResolveOfferings();
            if (owner != null && owner.EarnHand(OfferingHandKind.Horde))
            {
                return;
            }

            Debug.LogWarning("[HordeClearFlow] Horde offering UI unavailable; continuing without draft.", this);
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
