using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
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
    /// Which next rank may fill a recipe slot. Build tags are not consulted here.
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
                    return AllowsUncommon(nextRank, slot, encounter);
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

        private static bool AllowsUncommon(int nextRank, OfferingSlot slot, OfferingEncounter encounter)
        {
            if (encounter == OfferingEncounter.Horde && slot == OfferingSlot.Featured)
            {
                return true;
            }

            return nextRank >= 2
                && encounter == OfferingEncounter.Elite
                && slot == OfferingSlot.Uncommon;
        }

        private static bool AllowsRare(int nextRank, bool isLast, OfferingSlot slot, OfferingEncounter encounter)
        {
            if (encounter == OfferingEncounter.Horde && slot == OfferingSlot.Featured)
            {
                return nextRank == 1 || !isLast;
            }

            if (encounter == OfferingEncounter.Elite && slot == OfferingSlot.Rare)
            {
                return nextRank > 1 || isLast;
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
            if (!isLast && encounter == OfferingEncounter.Elite && slot == OfferingSlot.Featured)
            {
                return true;
            }

            return isLast && encounter == OfferingEncounter.Boss && slot == OfferingSlot.Legendary;
        }

        private static bool TagsLean(IBoon boon, IDraftSympathy sympathy)
        {
            if (boon == null || sympathy == null || !sympathy.IsArmed)
            {
                return false;
            }

            var tags = boon.Tags;
            var lean = sympathy.LeanToward;
            var drop = sympathy.Drop;
            if (tags == null || lean == null || lean.Count == 0)
            {
                return false;
            }

            if (ContainsAny(tags, drop))
            {
                return false;
            }

            return ContainsAny(tags, lean);
        }

        private static bool ContainsAny(IReadOnlyList<BuildTag> owned, IReadOnlyList<BuildTag> wanted)
        {
            if (owned == null || wanted == null)
            {
                return false;
            }

            for (var i = 0; i < owned.Count; i++)
            {
                for (var j = 0; j < wanted.Count; j++)
                {
                    if (owned[i] == wanted[j])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
