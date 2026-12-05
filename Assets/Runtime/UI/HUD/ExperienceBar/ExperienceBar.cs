using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public class ExperienceBar : MonoBehaviour
    {
        [SerializeField]
        private ExperienceBehaviour entity;
        [SerializeField]
        private ExperienceBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private RunUiCoordinator offeringQueue;

        private ExperienceBarPresenter presenter;
        private ISignalBus bus;
        private bool subscribedToQueue;

        private void Awake()
        {
            this.ResolveOfferingQueue();
            this.presenter = new ExperienceBarPresenter(this.view, this.signalBus, this.entity);
            this.presenter.Initialize();

            if (this.view != null)
            {
                this.view.PendingOfferingsClicked += this.OnPendingOfferingsClicked;
            }

            this.SubscribePendingCountSources();
        }

        private void Start()
        {
            // Coordinator may spawn/bind after HUD Awake in some scene setups.
            this.ResolveOfferingQueue();
            this.SubscribePendingCountSources();

            if (this.entity == null || this.entity.Experience == null || this.view == null)
            {
                this.RefreshPendingOfferingCount();
                return;
            }

            IExperience experience = this.entity.Experience;
            this.view.SetLevel(experience.Level);
            this.view.SetTo(experience.GetPercentage());
            this.RefreshPendingOfferingCount();
        }

        private void OnDestroy()
        {
            if (this.view != null)
            {
                this.view.PendingOfferingsClicked -= this.OnPendingOfferingsClicked;
            }

            if (this.offeringQueue != null && this.subscribedToQueue)
            {
                this.offeringQueue.PendingLevelUpCountChanged -= this.RefreshPendingOfferingCount;
                this.subscribedToQueue = false;
            }

            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUpSignal);
            this.presenter?.Dispose();
        }

        private void OnPendingOfferingsClicked()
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
            // Belt-and-suspenders: refresh after the coordinator has enqueued.
            this.RefreshPendingOfferingCount();
        }

        private void RefreshPendingOfferingCount()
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
            this.view.SetPendingOfferingCount(count);
        }

        private void SubscribePendingCountSources()
        {
            if (this.offeringQueue != null && !this.subscribedToQueue)
            {
                this.offeringQueue.PendingLevelUpCountChanged += this.RefreshPendingOfferingCount;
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
