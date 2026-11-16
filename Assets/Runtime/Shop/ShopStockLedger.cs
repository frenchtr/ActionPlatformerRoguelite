using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Persists each shop room's drawn stock (including sold flags) for the current run.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Shop Stock Ledger",
        menuName = "Action Platformer/Shop/Shop Stock Ledger")]
    public sealed class ShopStockLedger : ScriptableObject, IShopStockLedger
    {
        private readonly Dictionary<string, List<ShopStockItem>> byShopId =
            new(StringComparer.Ordinal);

        public IReadOnlyList<ShopStockItem> GetOrCreate(
            string shopId,
            Func<IReadOnlyList<ShopStockItem>> draw)
        {
            if (string.IsNullOrEmpty(shopId))
            {
                throw new ArgumentException("Shop id is required.", nameof(shopId));
            }

            if (draw == null)
            {
                throw new ArgumentNullException(nameof(draw));
            }

            if (this.byShopId.TryGetValue(shopId, out var existing))
            {
                return existing;
            }

            var drawn = draw() ?? Array.Empty<ShopStockItem>();
            var stock = new List<ShopStockItem>(drawn.Count);
            for (var i = 0; i < drawn.Count; i++)
            {
                if (drawn[i] != null)
                {
                    stock.Add(drawn[i]);
                }
            }

            this.byShopId[shopId] = stock;
            return stock;
        }

        public void Clear()
        {
            this.byShopId.Clear();
        }
    }
}
