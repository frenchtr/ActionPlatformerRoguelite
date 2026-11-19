using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry
{
    /// <summary>
    /// HUD chrome that opens the meta shop screen. Visible only while Hub chrome is available.
    /// </summary>
    public sealed class HubMetaShopEntry : MonoBehaviour
    {
        [SerializeField]
        private HubMetaShopEntryView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private MetaShopScreen metaShopScreen;
        [SerializeField]
        private RunController runController;
        [SerializeField]
        private ApplicationService applicationService;

        private HubMetaShopEntryPresenter presenter;

        private void Awake()
        {
            this.ResolveDependencies();

            if (this.view == null)
            {
                this.view = this.GetComponent<HubMetaShopEntryView>();
            }

            var initiallyAvailable = this.runController == null || !this.runController.RunActive;
            this.presenter = new HubMetaShopEntryPresenter(
                this.view,
                this.signalBus,
                this.wallet,
                onOpenShopRequested: this.OpenShop,
                onHubChromeUnavailable: this.CloseShopIfOpen);
            this.presenter.Initialize(initiallyAvailable);
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        private void OpenShop()
        {
            this.ResolveDependencies();
            if (this.uiService == null || !this.uiService.IsBound || this.metaShopScreen == null)
            {
                Debug.LogWarning("[HubMetaShopEntry] Cannot open MetaShop — UIService or screen missing.", this);
                return;
            }

            this.uiService.Show(this.metaShopScreen);
        }

        private void CloseShopIfOpen()
        {
            this.ResolveDependencies();
            if (this.uiService != null
                && this.metaShopScreen != null
                && this.uiService.ActiveScreen == this.metaShopScreen)
            {
                this.uiService.Hide();
            }
        }

        private void ResolveDependencies()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.runController == null)
            {
                this.runController = this.applicationService?.RunLifecycle as RunController;
            }

            if (this.uiService == null)
            {
                this.uiService = this.applicationService?.UIService as UIService;
            }

            if (this.wallet == null)
            {
                var meta = this.applicationService?.MetaProgression as MetaProgressionService;
                this.wallet = meta != null ? meta.Wallet : null;
            }

            if (this.signalBus == null)
            {
                this.signalBus = this.applicationService?.SignalBus as ScriptableSignalBus;
            }
        }
    }
}
