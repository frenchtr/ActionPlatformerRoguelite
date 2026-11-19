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
            GameplaySceneContext.TryGet(out var context);
            context?.ResolveMissingReferences();

            if (this.metaShopScreen == null)
            {
                this.metaShopScreen = context?.UIRoot != null
                    ? context.UIRoot.MetaShopScreen
                    : null;
            }

            if (this.runController == null)
            {
                this.runController = context?.RunController;
            }

            if (this.uiService == null)
            {
                this.uiService = context?.UIService as UIService;
            }

            if (this.wallet == null)
            {
                var meta = context?.MetaProgression as MetaProgressionService
                    ?? ApplicationManager.Instance?.Service?.MetaProgression as MetaProgressionService;
                this.wallet = meta != null ? meta.Wallet : null;
            }
        }
    }
}
