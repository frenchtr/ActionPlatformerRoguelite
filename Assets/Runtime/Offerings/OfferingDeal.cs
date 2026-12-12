using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public static class OfferingDeal
    {
        public static IReadOnlyList<OfferingChoice> Draw(
            IReadOnlyList<OfferingChoice> candidates,
            OfferingEncounter encounter,
            IDraftSympathy sympathy,
            IOfferingPity pity,
            int count,
            Random random)
        {
            if (candidates == null || count <= 0)
            {
                return Array.Empty<OfferingChoice>();
            }

            random ??= new Random();
            var slots = OfferingRecipes.For(encounter);
            var take = Math.Min(count, slots.Length);
            var used = new List<OfferingChoice>();
            var result = new List<OfferingChoice>(take);
            for (var i = 0; i < take; i++)
            {
                var slot = slots[i];
                var pick = Pick(candidates, used, slot, encounter, sympathy, pity, random);
                if (pick == null)
                {
                    pity?.Owe(encounter, slot);
                    continue;
                }

                if (pick.IsBoon)
                {
                    pity?.ClearOwed(encounter, slot);
                }
                else
                {
                    pity?.Owe(encounter, slot);
                }

                used.Add(pick);
                result.Add(pick);
            }

            for (var i = 0; i < result.Count; i++)
            {
                var swap = random.Next(i, result.Count);
                (result[i], result[swap]) = (result[swap], result[i]);
            }

            return result;
        }

        private static OfferingChoice Pick(
            IReadOnlyList<OfferingChoice> candidates,
            List<OfferingChoice> used,
            OfferingSlot slot,
            OfferingEncounter encounter,
            IDraftSympathy sympathy,
            IOfferingPity pity,
            Random random)
        {
            var legal = new List<OfferingChoice>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (choice == null || !choice.IsBoon || Used(used, choice))
                {
                    continue;
                }

                var next = choice.OfferRank > 0 ? choice.OfferRank : 1;
                if (OfferingSlotRules.Allows(choice.Boon, next, slot, encounter, sympathy))
                {
                    legal.Add(choice);
                }
            }

            if (legal.Count == 0)
            {
                return UnusedHeal(candidates, used, random);
            }

            if (slot == OfferingSlot.Featured
                && encounter == OfferingEncounter.Elite
                && pity != null
                && pity.TryForcedEpic(out var forcedId))
            {
                for (var i = 0; i < legal.Count; i++)
                {
                    if (BoonIds.Of(legal[i].Boon) == forcedId)
                    {
                        return legal[i];
                    }
                }
            }

            if (slot == OfferingSlot.Featured && sympathy != null && sympathy.IsArmed)
            {
                var support = new List<OfferingChoice>();
                for (var i = 0; i < legal.Count; i++)
                {
                    if (Supports(legal[i], sympathy))
                    {
                        support.Add(legal[i]);
                    }
                }

                if (support.Count > 0)
                {
                    return support[random.Next(support.Count)];
                }
            }

            return legal[random.Next(legal.Count)];
        }

        private static bool Supports(OfferingChoice choice, IDraftSympathy sympathy)
        {
            var tags = choice.Tags;
            var lean = sympathy.LeanToward;
            var drop = sympathy.Drop;
            if (tags == null || lean == null)
            {
                return false;
            }

            var dropped = false;
            var leaned = false;
            for (var i = 0; i < tags.Count; i++)
            {
                if (drop != null)
                {
                    for (var j = 0; j < drop.Count; j++)
                    {
                        if (tags[i] == drop[j])
                        {
                            dropped = true;
                        }
                    }
                }

                for (var j = 0; j < lean.Count; j++)
                {
                    if (tags[i] == lean[j])
                    {
                        leaned = true;
                    }
                }
            }

            return leaned && !dropped;
        }

        private static OfferingChoice UnusedHeal(
            IReadOnlyList<OfferingChoice> candidates,
            List<OfferingChoice> used,
            Random random)
        {
            var heals = new List<OfferingChoice>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (choice != null && choice.IsHeal && !Used(used, choice))
                {
                    heals.Add(choice);
                }
            }

            if (heals.Count == 0)
            {
                return null;
            }

            return heals[random.Next(heals.Count)];
        }

        private static bool Used(List<OfferingChoice> used, OfferingChoice choice)
        {
            for (var i = 0; i < used.Count; i++)
            {
                if (choice.Boon != null && ReferenceEquals(used[i].Boon, choice.Boon))
                {
                    return true;
                }

                if (choice.Heal != null && ReferenceEquals(used[i].Heal, choice.Heal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
