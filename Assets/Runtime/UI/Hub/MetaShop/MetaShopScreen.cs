using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    /// <summary>
    /// Exclusive full-screen meta shop under <see cref="UIRoot"/> Screens layer.
    /// Opened from the Hub HUD entry button; pauses while visible.
    /// </summary>
    public sealed class MetaShopScreen : UIScreen
    {
        [SerializeField]
        private MetaShopView view;
        [SerializeField]
        private MetaProgressionService metaProgression;
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private UIRoot uiRoot;

        private MetaShopPresenter presenter;

        private void Awake()
        {
            this.ResolveDependencies();
            if (this.view == null)
            {
                this.view = this.GetComponent<MetaShopView>();
            }

            this.EnsurePresenter();
            this.view?.Hide();
            this.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        protected override void OnShown()
        {
            this.ResolveDependencies();
            this.EnsurePresenter();
            this.view?.Show();
            this.presenter?.Refresh();
        }

        protected override void OnHidden()
        {
            this.view?.Hide();
        }

        private void EnsurePresenter()
        {
            if (this.presenter != null)
            {
                this.presenter.Dispose();
                this.presenter = null;
            }

            if (this.view == null || this.metaProgression == null)
            {
                return;
            }

            this.presenter = new MetaShopPresenter(
                this.view,
                this.metaProgression,
                this.wallet,
                onCloseRequested: this.RequestClose);
            this.presenter.Initialize();
        }

        private void RequestClose()
        {
            var controller = this.ResolveController();
            if (controller != null && controller.ActiveScreen == this)
            {
                controller.Hide();
                return;
            }

            this.view?.Hide();
            this.gameObject.SetActive(false);
        }

        private UIController ResolveController()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot.Controller;
            }

            var root = FindAnyObjectByType<UIRoot>();
            return root != null ? root.Controller : null;
        }

        private void ResolveDependencies()
        {
            if (ApplicationManager.Instance?.Service == null)
            {
                return;
            }

            var service = ApplicationManager.Instance.Service;
            if (this.metaProgression == null)
            {
                this.metaProgression = service.MetaProgression as MetaProgressionService;
            }

            if (this.wallet == null && this.metaProgression != null)
            {
                this.wallet = this.metaProgression.Wallet;
            }

            if (this.uiRoot == null)
            {
                this.uiRoot = FindAnyObjectByType<UIRoot>();
            }
        }
    }
}
