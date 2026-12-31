namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Shops
{
    /// <summary>
    /// Shops stock lifetime. A new Run asks Shops to clear; Runs does not wipe the ledger itself.
    /// </summary>
    public sealed class ShopsStock : IShops
    {
        private readonly IShopStockLedger ledger;

        public ShopsStock(IShopStockLedger ledger)
        {
            this.ledger = ledger;
        }

        public void ClearStock()
        {
            this.ledger?.Clear();
        }

        public void ResetForNewRun()
        {
            this.ClearStock();
        }
    }
}
