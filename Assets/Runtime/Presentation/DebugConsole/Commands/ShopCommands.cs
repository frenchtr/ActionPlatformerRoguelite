#if UNITY_EDITOR || DEBUG
using System.Text;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class ShopCommands
    {
        [Command("shop.list", "List known shop ids.")]
        private static string List()
        {
            var ids = DebugConsolePlayerResolver.ListShopIds();
            if (ids.Count == 0)
            {
                return "shops: (none)";
            }

            var sb = new StringBuilder("shops:");
            for (var i = 0; i < ids.Count; i++)
            {
                sb.Append(' ').Append(ids[i]);
            }

            return sb.ToString();
        }

        [Command("shop.status", "Describe open shop stock, or resolved shop id.")]
        private static string Status(string shopId = null)
        {
            var shops = ShopsAccess.Current;
            if (shops != null && shops.IsOpen)
            {
                if (string.IsNullOrWhiteSpace(shopId)
                    || string.Equals(shopId, shops.OpenShopId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return Describe(shops);
                }
            }

            if (!DebugConsolePlayerResolver.TryResolveShopId(shopId, out var resolved, out var source))
            {
                return "No shop context. Use shop.list, shop.open, or select shop <id>.";
            }

            return $"shop={resolved} via={source} (menu not open).";
        }

        [Command("shop.open", "Open the shop visit for the resolved shop id.")]
        private static string Open(string shopId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveShopId(shopId, out var resolved, out var source))
            {
                return "No shop context. Use shop.list or select shop <id>.";
            }

            var shops = ShopsAccess.Current;
            if (shops == null)
            {
                return "Shops service not bound.";
            }

            return shops.OpenShop(resolved)
                ? $"Opened shop '{resolved}' (via={source})."
                : $"Failed to open shop '{resolved}'.";
        }

        [Command("shop.buy", "Buy open shop stock by index.")]
        private static string Buy(int index)
        {
            var shops = ShopsAccess.Current;
            if (shops == null || !shops.IsOpen)
            {
                return "No open shop. Use shop.open first.";
            }

            return shops.TryPurchase(index)
                ? $"Bought shop index {index}. {Describe(shops)}"
                : $"Buy failed for index {index}. {Describe(shops)}";
        }

        [Command("shop.leave", "Leave the open shop visit.")]
        private static string Leave()
        {
            var shops = ShopsAccess.Current;
            if (shops == null || !shops.IsOpen)
            {
                return "No open shop.";
            }

            shops.Leave();
            return "Left shop.";
        }

        [Command("shop.stock.reset", "Clear shop stock ledger entry (omit id to clear all).")]
        private static string StockReset(string shopId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveShopStockLedger(out var ledger))
            {
                return "Shop stock ledger not found.";
            }

            if (string.IsNullOrWhiteSpace(shopId))
            {
                ledger.Clear();
                return "Cleared all shop stock ledger entries.";
            }

            return ledger.Clear(shopId.Trim())
                ? $"Cleared shop stock for '{shopId.Trim()}'."
                : $"No ledger entry for '{shopId.Trim()}'.";
        }

        private static string Describe(IShops shops)
        {
            var stock = shops.Stock;
            var sb = new StringBuilder();
            sb.Append($"shopId={shops.OpenShopId} gold={shops.GoldOnHand} | ");
            for (var i = 0; i < stock.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(" | ");
                }

                var item = stock[i];
                var name = item?.Choice?.DisplayName ?? "(null)";
                var sold = item != null && item.IsSold ? "sold" : $"price={shops.GetPrice(i)}";
                sb.Append($"{i}:{name}({sold})");
            }

            return sb.ToString();
        }
    }
}
#endif
