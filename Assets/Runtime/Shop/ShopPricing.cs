using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    public static class ShopPricing
    {
        /// <summary>
        /// Applies a shop-price multiplier to a list price. Multiplier is clamped to [0.1, 2].
        /// </summary>
        public static int Apply(int listPrice, float multiplier)
        {
            var scaled = listPrice * Mathf.Clamp(multiplier, 0.1f, 2f);
            return Mathf.Max(0, Mathf.CeilToInt(scaled));
        }
    }
}