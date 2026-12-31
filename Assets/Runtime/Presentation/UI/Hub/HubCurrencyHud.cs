using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub
{
    /// <summary>
    /// Hub-only HUD composition root for the persistent meta-currency balance.
    /// Start-run is owned by the Hub exit Gate via <c>RunController</c> when present.
    /// </summary>
    public sealed class HubCurrencyHud : MonoBehaviour
    {
        [SerializeField]
        private MetaCurrencyWallet wallet;

        [SerializeField]
        private HubCurrencyView view;

        private HubCurrencyPresenter presenter;

        private void Awake()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<HubCurrencyView>()
                    ?? this.GetComponentInChildren<HubCurrencyView>(true);
            }
        }

        private void OnEnable()
        {
            this.presenter?.Dispose();
            this.presenter = new HubCurrencyPresenter(this.view, this.wallet);
            this.presenter.Initialize();
        }

        private void OnDisable()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
