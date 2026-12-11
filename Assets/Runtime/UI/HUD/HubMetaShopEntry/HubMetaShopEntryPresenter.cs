using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry
{
    public sealed class HubMetaShopEntryPresenter
    {
        private readonly IHubMetaShopEntryView view;
        private readonly ISignalBus signalBus;
        private readonly MetaCurrencyWallet wallet;
        private readonly Action onOpenShopRequested;
        private readonly Action onHubChromeUnavailable;

        public HubMetaShopEntryPresenter(
            IHubMetaShopEntryView view,
            ISignalBus signalBus,
            MetaCurrencyWallet wallet,
            Action onOpenShopRequested,
            Action onHubChromeUnavailable = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus;
            this.wallet = wallet;
            this.onOpenShopRequested = onOpenShopRequested;
            this.onHubChromeUnavailable = onHubChromeUnavailable;
        }

        public void Initialize(bool initiallyAvailable)
        {
            this.view.OpenShopClicked += this.OnOpenShopClicked;
            if (this.signalBus != null)
            {
                this.signalBus.Subscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);
            }

            if (this.wallet != null)
            {
                this.wallet.BalanceChanged += this.RefreshBalance;
            }

            this.view.SetVisible(initiallyAvailable);
            this.RefreshBalance();
        }

        public void Dispose()
        {
            this.view.OpenShopClicked -= this.OnOpenShopClicked;
            if (this.signalBus != null)
            {
                this.signalBus.Unsubscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);
            }

            if (this.wallet != null)
            {
                this.wallet.BalanceChanged -= this.RefreshBalance;
            }
        }

        private void OnHubChromeChanged(HubChromeAvailabilityChangedSignal signal)
        {
            this.view.SetVisible(signal.IsAvailable);
            if (signal.IsAvailable)
            {
                this.RefreshBalance();
            }
            else
            {
                this.onHubChromeUnavailable?.Invoke();
            }
        }

        private void OnOpenShopClicked()
        {
            this.onOpenShopRequested?.Invoke();
        }

        private void RefreshBalance()
        {
            this.view.SetBalance(this.wallet != null ? this.wallet.Balance : 0);
        }
    }
}
