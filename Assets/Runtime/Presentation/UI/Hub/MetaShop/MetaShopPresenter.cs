using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop
{
    public sealed class MetaShopPresenter
    {
        private readonly IMetaShopView view;
        private readonly IMetaProgressionService metaProgression;
        private readonly MetaCurrencyWallet wallet;
        private readonly Action onCloseRequested;

        public MetaShopPresenter(
            IMetaShopView view,
            IMetaProgressionService metaProgression,
            MetaCurrencyWallet wallet,
            Action onCloseRequested = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.metaProgression = metaProgression ?? throw new ArgumentNullException(nameof(metaProgression));
            this.wallet = wallet;
            this.onCloseRequested = onCloseRequested;
        }

        public void Initialize()
        {
            this.view.PurchaseClicked += this.OnPurchaseClicked;
            this.view.CloseClicked += this.OnCloseClicked;
            this.Refresh();
        }

        public void Dispose()
        {
            this.view.PurchaseClicked -= this.OnPurchaseClicked;
            this.view.CloseClicked -= this.OnCloseClicked;
        }

        public void Refresh()
        {
            var balance = this.wallet != null ? this.wallet.Balance : 0;
            this.view.SetBalance(balance);

            var catalog = this.metaProgression.Upgrades;
            var rows = new List<MetaShopRowPresentation>(catalog?.Count ?? 0);
            if (catalog != null)
            {
                for (var i = 0; i < catalog.Count; i++)
                {
                    var upgrade = catalog[i];
                    if (upgrade == null)
                    {
                        continue;
                    }

                    var owned = this.metaProgression.Owns(upgrade.Id);
                    rows.Add(new MetaShopRowPresentation
                    {
                        Id = upgrade.Id,
                        Title = upgrade.DisplayName,
                        Description = MetaShopCopy.Describe(upgrade),
                        Cost = upgrade.Cost,
                        IsOwned = owned,
                        CanAfford = !owned && balance >= upgrade.Cost,
                    });
                }
            }

            this.view.SetRows(rows);
        }

        private void OnPurchaseClicked(string upgradeId)
        {
            if (string.IsNullOrEmpty(upgradeId))
            {
                return;
            }

            var catalog = this.metaProgression.Upgrades;
            if (catalog == null)
            {
                return;
            }

            MetaUpgradeDefinition match = null;
            for (var i = 0; i < catalog.Count; i++)
            {
                var upgrade = catalog[i];
                if (upgrade != null && upgrade.Id == upgradeId)
                {
                    match = upgrade;
                    break;
                }
            }

            if (match == null)
            {
                return;
            }

            if (this.metaProgression.TryPurchase(match))
            {
                this.Refresh();
            }
        }

        private void OnCloseClicked()
        {
            this.onCloseRequested?.Invoke();
        }
    }
}
