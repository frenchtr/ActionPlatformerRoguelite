using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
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
        private UIRoot uiRoot;

        [SerializeField]
        private string roomId = EliteEncounterDirector.DefaultRoomId;

        private EliteClearFlow flow;

        public EliteClearFlow Flow => this.flow;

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
            if (this.uiRoot != null && this.uiRoot.PushEliteOffering())
            {
                return;
            }

            Debug.LogWarning("[EliteClearFlow] Elite offering UI unavailable; continuing without draft.", this);
        }
    }
}
