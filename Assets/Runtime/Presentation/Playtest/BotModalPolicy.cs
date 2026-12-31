using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    public struct BotShopItem
    {
        public int Price;
        public bool Sold;
    }

    /// <summary>
    /// Modal choices for a watched run. Offerings take the first card.
    /// Shops buy the first item the wallet can afford, skipping sold stock.
    /// </summary>
    public static class BotModalPolicy
    {
        public static int OfferingPick(int choiceCount)
        {
            return choiceCount > 0 ? 0 : -1;
        }

        public static int FirstAffordable(IReadOnlyList<BotShopItem> items, int gold)
        {
            if (items == null)
            {
                return -1;
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (!items[i].Sold && items[i].Price <= gold)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
