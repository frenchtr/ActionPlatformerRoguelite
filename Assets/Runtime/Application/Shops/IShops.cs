namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// Shops owner. Open a visit, purchase, leave, and clear stock.
    /// A purchase spends Gold through Runs and grants through Rewards.
    /// </summary>
    public interface IShops
    {
        bool IsOpen { get; }

        string OpenShopId { get; }

        bool OpenShop(string shopId = null);

        bool TryPurchase(int index);

        void Leave();

        void ClearStock();
    }
}
