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
        private UIRoot uiRoot;
        [SerializeField]
        private MetaShopScreen metaShopScreen;
        [SerializeField]
        private RunController runController;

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
            if (this.uiRoot?.Controller == null || this.metaShopScreen == null)
            {
                Debug.LogWarning("[HubMetaShopEntry] Cannot open MetaShop — UIRoot or screen missing.", this);
                return;
            }

            this.uiRoot.Controller.Show(this.metaShopScreen);
        }

        private void CloseShopIfOpen()
        {
            this.ResolveDependencies();
            var controller = this.uiRoot != null ? this.uiRoot.Controller : null;
            if (controller != null
                && this.metaShopScreen != null
                && controller.ActiveScreen == this.metaShopScreen)
            {
                controller.Hide();
            }
        }

        private void ResolveDependencies()
        {
            if (this.uiRoot == null)
            {
                this.uiRoot = FindAnyObjectByType<UIRoot>();
            }

            if (this.metaShopScreen == null)
            {
                this.metaShopScreen = FindAnyObjectByType<MetaShopScreen>(FindObjectsInactive.Include);
            }

            if (this.runController == null)
            {
                this.runController = FindAnyObjectByType<RunController>();
            }

            if (this.wallet == null)
            {
                var meta = ApplicationManager.Instance?.Service?.MetaProgression as MetaProgressionService;
                this.wallet = meta != null ? meta.Wallet : null;
            }
        }
    }
}
