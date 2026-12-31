namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// Optional presentation window for a Shops visit. Shops owns the visit and works
    /// when no window is bound, such as in tests or the debug console with no Shop screen.
    /// </summary>
    public interface IShopWindow
    {
        bool ShowShop(string shopId);

        void HideShop();
    }
}
