using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    public enum OfferingEncounter
    {
        Horde = 0,
        Elite = 1,
        Boss = 2,
    }

    public enum OfferingSlot
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4,
        Featured = 5,
    }

    public static class OfferingRecipes
    {
        public static OfferingSlot[] For(OfferingEncounter encounter)
        {
            return encounter switch
            {
                OfferingEncounter.Elite => new[]
                {
                    OfferingSlot.Uncommon,
                    OfferingSlot.Rare,
                    OfferingSlot.Featured,
                },
                OfferingEncounter.Boss => new[]
                {
                    OfferingSlot.Rare,
                    OfferingSlot.Epic,
                    OfferingSlot.Legendary,
                },
                _ => new[]
                {
                    OfferingSlot.Common,
                    OfferingSlot.Common,
                    OfferingSlot.Featured,
                },
            };
        }
    }

    /// <summary>
    /// Which Boon may fill a recipe slot. Recipe slots follow Rarity. Rank is take count.
    /// Rank does not gate Elite slots. Elite Featured is Rare or better.
    /// Build tags are not consulted here.
    /// </summary>
    public static class OfferingSlotRules
    {
        public static bool Allows(
            IBoon boon,
            int nextRank,
            OfferingSlot slot,
            OfferingEncounter encounter,
            IDraftSympathy sympathy)
        {
            if (boon == null || nextRank < 1)
            {
                return false;
            }

            var cap = boon.RankCap;
            var isLast = cap > 0 && nextRank >= cap;
            switch (boon.Rarity)
            {
                case BoonRarity.Common:
                    return slot == OfferingSlot.Common;
                case BoonRarity.Uncommon:
                    return AllowsUncommon(slot, encounter);
                case BoonRarity.Rare:
                    return AllowsRare(nextRank, isLast, slot, encounter);
                case BoonRarity.Epic:
                    return AllowsEpic(boon, nextRank, isLast, slot, encounter, sympathy);
                case BoonRarity.Legendary:
                    return AllowsLegendary(isLast, slot, encounter);
                default:
                    return false;
            }
        }

        private static bool AllowsUncommon(OfferingSlot slot, OfferingEncounter encounter)
        {
            if (encounter == OfferingEncounter.Horde && slot == OfferingSlot.Featured)
            {
                return true;
            }

            return encounter == OfferingEncounter.Elite
                && slot == OfferingSlot.Uncommon;
        }

        private static bool AllowsRare(int nextRank, bool isLast, OfferingSlot slot, OfferingEncounter encounter)
        {
            if (encounter == OfferingEncounter.Horde && slot == OfferingSlot.Featured)
            {
                return nextRank == 1 || !isLast;
            }

            if (encounter == OfferingEncounter.Elite
                && (slot == OfferingSlot.Rare || slot == OfferingSlot.Featured))
            {
                return true;
            }

            return isLast && encounter == OfferingEncounter.Boss && slot == OfferingSlot.Rare;
        }

        private static bool AllowsEpic(
            IBoon boon,
            int nextRank,
            bool isLast,
            OfferingSlot slot,
            OfferingEncounter encounter,
            IDraftSympathy sympathy)
        {
            if (encounter == OfferingEncounter.Horde && slot == OfferingSlot.Featured)
            {
                return nextRank == 1 && TagsLean(boon, sympathy);
            }

            if (encounter == OfferingEncounter.Elite && slot == OfferingSlot.Featured)
            {
                return true;
            }

            return isLast && encounter == OfferingEncounter.Boss && slot == OfferingSlot.Epic;
        }

        private static bool AllowsLegendary(bool isLast, OfferingSlot slot, OfferingEncounter encounter)
        {
            if (encounter == OfferingEncounter.Elite && slot == OfferingSlot.Featured)
            {
                return true;
            }

            return isLast && encounter == OfferingEncounter.Boss && slot == OfferingSlot.Legendary;
        }

        private static bool TagsLean(IBoon boon, IDraftSympathy sympathy)
        {
            return OfferingTagLean.Leans(boon, sympathy);
        }
    }
}
