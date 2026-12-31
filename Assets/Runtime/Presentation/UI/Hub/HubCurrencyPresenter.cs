using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub
{
    public sealed class HubCurrencyPresenter : IDisposable
    {
        private readonly IHubCurrencyView view;
        private readonly MetaCurrencyWallet wallet;

        public HubCurrencyPresenter(IHubCurrencyView view, MetaCurrencyWallet wallet)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.wallet = wallet;
        }

        public void Initialize()
        {
            if (this.wallet != null)
            {
                this.wallet.BalanceChanged += this.Refresh;
            }

            this.Refresh();
        }

        public void Dispose()
        {
            if (this.wallet != null)
            {
                this.wallet.BalanceChanged -= this.Refresh;
            }
        }

        public void Refresh()
        {
            var balance = this.wallet != null ? this.wallet.Balance : 0;
            this.view.SetCurrencyText($"Currency: {balance}");
        }
    }
}
