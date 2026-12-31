using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.PendingOfferingBadge
{
    /// <summary>
    /// HUD chrome for deferred level-up offerings. Lives as a direct HUD child so layout
    /// can move independently of the Experience Bar.
    /// </summary>
    public class PendingOfferingBadge : MonoBehaviour
    {
        [SerializeField]
        private PendingOfferingBadgeView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private RunUiCoordinator offeringQueue;

        private ISignalBus bus;
        private bool subscribedToQueue;

        private void Awake()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<PendingOfferingBadgeView>();
            }

            this.ResolveOfferingQueue();

            if (this.view != null)
            {
                this.view.Clicked += this.OnClicked;
            }

            this.SubscribePendingCountSources();
        }

        private void Start()
        {
            this.ResolveOfferingQueue();
            this.SubscribePendingCountSources();
            this.RefreshPendingCount();
        }

        private void OnDestroy()
        {
            if (this.view != null)
            {
                this.view.Clicked -= this.OnClicked;
            }

            if (this.offeringQueue != null && this.subscribedToQueue)
            {
                this.offeringQueue.PendingLevelUpCountChanged -= this.RefreshPendingCount;
                this.subscribedToQueue = false;
            }

            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUpSignal);
        }

        private void OnClicked()
        {
            if (this.uiService != null && this.uiService.IsBound)
            {
                this.uiService.TryOpenPendingLevelUpOffering();
                return;
            }

            this.offeringQueue?.TryOpenNextLevelUp();
        }

        private void OnLevelUpSignal(LevelUpSignal _)
        {
            this.RefreshPendingCount();
        }

        private void RefreshPendingCount()
        {
            if (this.view == null)
            {
                return;
            }

            var count = this.offeringQueue != null
                ? this.offeringQueue.PendingLevelUpCount
                : this.uiService != null
                    ? this.uiService.PendingLevelUpOfferingCount
                    : 0;
            this.view.SetPendingCount(count);
        }

        private void SubscribePendingCountSources()
        {
            if (this.offeringQueue != null && !this.subscribedToQueue)
            {
                this.offeringQueue.PendingLevelUpCountChanged += this.RefreshPendingCount;
                this.subscribedToQueue = true;
            }

            if (this.bus == null && this.signalBus != null)
            {
                this.bus = this.signalBus;
                this.bus.Subscribe<LevelUpSignal>(this.OnLevelUpSignal);
            }
        }

        private void ResolveOfferingQueue()
        {
            if (this.offeringQueue != null)
            {
                return;
            }

            this.offeringQueue = this.GetComponentInParent<RunUiCoordinator>(true);
            if (this.offeringQueue != null)
            {
                return;
            }

            this.offeringQueue = Object.FindFirstObjectByType<RunUiCoordinator>();
        }
    }
}
