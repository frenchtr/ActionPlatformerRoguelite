using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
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
        private UIRoot uiRoot;

        private BossClearFlow flow;

        public BossClearFlow Flow => this.flow;

        private void Awake()
        {
            if (this.runEndTracker == null)
            {
                this.runEndTracker = UnityEngine.Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
            }

            if (this.uiRoot == null)
            {
                this.uiRoot = UnityEngine.Object.FindFirstObjectByType<UIRoot>();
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
                this.PushBossOfferingOrFallback);
        }

        private void OnDestroy()
        {
            this.flow?.Dispose();
        }

        private void PushBossOfferingOrFallback()
        {
            if (this.uiRoot != null && this.uiRoot.PushBossOffering())
            {
                return;
            }

            Debug.LogWarning("[BossClearFlow] Boss offering UI unavailable; ending as Victory.", this);
            // Keep Flow waiting flag consistent by completing through the tracker only once.
            if (this.runEndTracker.Tracker is { HasEnded: false })
            {
                this.runEndTracker.Tracker.CompleteBossVictory();
            }
        }
    }
}
