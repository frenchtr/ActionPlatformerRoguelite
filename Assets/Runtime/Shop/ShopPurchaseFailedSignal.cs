namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Published when a shop buy attempt is rejected (cannot afford / invalid index).
    /// </summary>
    public readonly struct ShopPurchaseFailedSignal
    {
        public int Index { get; init; }
    }
}
