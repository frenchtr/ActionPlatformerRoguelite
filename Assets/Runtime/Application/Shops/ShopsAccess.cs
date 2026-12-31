namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// Bound Shops visit. Counters open a shop through this instead of UI internals.
    /// </summary>
    public static class ShopsAccess
    {
        private static IShops shops;

        public static IShops Current => shops;

        public static void Bind(IShops value)
        {
            shops = value;
        }

        public static void Unbind(IShops value)
        {
            if (ReferenceEquals(shops, value))
            {
                shops = null;
            }
        }
    }
}
