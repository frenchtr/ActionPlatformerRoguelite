using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RunCurrency
{
    public sealed class RunCurrencyPresenter : IDisposable
    {
        private readonly IRunCurrencyView view;
        private readonly ISignalBus signalBus;
        private readonly MetaCurrencyWallet metaWallet;
        private readonly Func<IGoldBalanceSource> resolveGold;
        private IGoldBalanceSource gold;

        public RunCurrencyPresenter(
            IRunCurrencyView view,
            ISignalBus signalBus,
            MetaCurrencyWallet metaWallet,
            Func<IGoldBalanceSource> resolveGold)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus;
            this.metaWallet = metaWallet;
            this.resolveGold = resolveGold;
        }

        public void Initialize(bool visibleForRun)
        {
            if (this.signalBus != null)
            {
                this.signalBus.Subscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);
            }

            if (this.metaWallet != null)
            {
                this.metaWallet.BalanceChanged += this.RefreshMeta;
            }

            this.BindGold(this.resolveGold?.Invoke());
            this.RefreshMeta();
            this.view.SetVisible(visibleForRun);
        }

        public void Dispose()
        {
            if (this.signalBus != null)
            {
                this.signalBus.Unsubscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);
            }

            if (this.metaWallet != null)
            {
                this.metaWallet.BalanceChanged -= this.RefreshMeta;
            }

            this.UnbindGold();
        }

        private void OnHubChromeChanged(HubChromeAvailabilityChangedSignal signal)
        {
            var inRun = !signal.IsAvailable;
            if (inRun)
            {
                this.BindGold(this.resolveGold?.Invoke());
                this.RefreshMeta();
            }

            this.view.SetVisible(inRun);
        }

        private void BindGold(IGoldBalanceSource next)
        {
            if (ReferenceEquals(this.gold, next))
            {
                this.RefreshGold();
                return;
            }

            this.UnbindGold();
            this.gold = next;
            if (this.gold != null)
            {
                this.gold.BalanceChanged += this.RefreshGold;
            }

            this.RefreshGold();
        }

        private void UnbindGold()
        {
            if (this.gold == null)
            {
                return;
            }

            this.gold.BalanceChanged -= this.RefreshGold;
            this.gold = null;
        }

        private void RefreshGold()
        {
            this.view.SetGold(this.gold != null ? this.gold.Balance : 0);
        }

        private void RefreshMeta()
        {
            this.view.SetMetaCurrency(this.metaWallet != null ? this.metaWallet.Balance : 0);
        }
    }
}
