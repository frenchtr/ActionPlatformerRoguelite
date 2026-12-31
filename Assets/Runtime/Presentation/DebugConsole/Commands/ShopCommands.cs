#if UNITY_EDITOR || DEBUG
using System.Text;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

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
            if (DebugConsolePlayerResolver.TryResolveShopScreen(out var screen) && screen.IsShowingShop)
            {
                if (string.IsNullOrWhiteSpace(shopId)
                    || string.Equals(shopId, screen.OpenShopId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return screen.DescribeOpenStock();
                }
            }

            if (!DebugConsolePlayerResolver.TryResolveShopId(shopId, out var resolved, out var source))
            {
                return "No shop context. Use shop.list, shop.open, or select shop <id>.";
            }

            return $"shop={resolved} via={source} (menu not open).";
        }

        [Command("shop.open", "Open the shop overlay for the resolved shop id.")]
        private static string Open(string shopId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveShopId(shopId, out var resolved, out var source))
            {
                return "No shop context. Use shop.list or select shop <id>.";
            }

            if (!DebugConsolePlayerResolver.TryResolveUiService(out var ui) || !ui.IsBound)
            {
                return "UIService not bound.";
            }

            var shops = TravisRFrench.ActionPlatformerRoguelite.Application.Shops.ShopsAccess.Current;
            var opened = shops != null && shops.OpenShop(resolved);
            if (!opened)
            {
                opened = ui.PushShop(resolved);
            }

            return opened
                ? $"Opened shop '{resolved}' (via={source})."
                : $"Failed to open shop '{resolved}'.";
        }

        [Command("shop.buy", "Buy open shop stock by index.")]
        private static string Buy(int index)
        {
            if (!DebugConsolePlayerResolver.TryResolveShopScreen(out var screen) || !screen.IsShowingShop)
            {
                return "No open shop. Use shop.open first.";
            }

            var shops = TravisRFrench.ActionPlatformerRoguelite.Application.Shops.ShopsAccess.Current;
            var bought = shops != null ? shops.TryPurchase(index) : screen.TryBuyItem(index);
            return bought
                ? $"Bought shop index {index}. {screen.DescribeOpenStock()}"
                : $"Buy failed for index {index}. {screen.DescribeOpenStock()}";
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
    }
}
#endif
