using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    public sealed class MetaShopPresenter
    {
        private readonly IMetaShopView view;
        private readonly IMetaProgressionService metaProgression;
        private readonly MetaCurrencyWallet wallet;

        public MetaShopPresenter(
            IMetaShopView view,
            IMetaProgressionService metaProgression,
            MetaCurrencyWallet wallet)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.metaProgression = metaProgression ?? throw new ArgumentNullException(nameof(metaProgression));
            this.wallet = wallet;
        }

        public void Initialize()
        {
            this.view.PurchaseClicked += this.OnPurchaseClicked;
            this.Refresh();
        }

        public void Dispose()
        {
            this.view.PurchaseClicked -= this.OnPurchaseClicked;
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
                        Description = upgrade.Description,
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
    }
}
