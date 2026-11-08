using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    public sealed class MetaShop : MonoBehaviour
    {
        [SerializeField]
        private MetaShopView view;
        [SerializeField]
        private MetaProgressionService metaProgression;
        [SerializeField]
        private MetaCurrencyWallet wallet;

        private MetaShopPresenter presenter;

        private void Awake()
        {
            this.ResolveDependencies();

            if (this.view == null)
            {
                this.view = this.GetComponent<MetaShopView>();
            }

            this.presenter = new MetaShopPresenter(this.view, this.metaProgression, this.wallet);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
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
        }
    }
}
