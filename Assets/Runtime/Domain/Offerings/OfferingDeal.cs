using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    /// <summary>
    /// Pure Hand draw. Recipe, slot rules, Featured, Draft Sympathy, and Pity steering
    /// live here. Pity changes are reported in the result, not written while drawing.
    /// </summary>
    public static class OfferingDeal
    {
        public static OfferingDrawResult Draw(
            IReadOnlyList<OfferingChoice> candidates,
            OfferingEncounter encounter,
            IDraftSympathy sympathy,
            IOfferingPity pity,
            int count,
            Random random)
        {
            if (candidates == null || count <= 0)
            {
                return OfferingDrawResult.Empty;
            }

            random ??= new Random();
            var slots = OfferingRecipes.For(encounter);
            var take = Math.Min(count, slots.Length);
            var used = new List<OfferingChoice>();
            var result = new List<OfferingChoice>(take);
            var pityChanges = new List<OfferingPityChange>();
            for (var i = 0; i < take; i++)
            {
                var slot = slots[i];
                var pick = Pick(candidates, used, slot, encounter, sympathy, pity, random);
                if (pick == null)
                {
                    pityChanges.Add(new OfferingPityChange(encounter, slot, owed: true));
                    continue;
                }

                pityChanges.Add(new OfferingPityChange(encounter, slot, owed: !pick.IsBoon));
                used.Add(pick);
                result.Add(pick);
            }

            for (var i = 0; i < result.Count; i++)
            {
                var swap = random.Next(i, result.Count);
                (result[i], result[swap]) = (result[swap], result[i]);
            }

            return new OfferingDrawResult(result, pityChanges);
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
                    if (OfferingTagLean.Leans(legal[i].Boon, sympathy))
                    {
                        support.Add(legal[i]);
                    }
                }

                if (support.Count > 0)
                {
                    var supported = PickWeighted(support, random);
                    if (supported != null)
                    {
                        return supported;
                    }
                }
            }

            var picked = PickWeighted(legal, random);
            return picked ?? UnusedHeal(candidates, used, random);
        }

        public static OfferingChoice PickWeighted(List<OfferingChoice> legal, Random random)
        {
            if (legal == null || legal.Count == 0)
            {
                return null;
            }

            random ??= new Random();
            var total = 0f;
            for (var i = 0; i < legal.Count; i++)
            {
                var weight = legal[i] != null ? legal[i].Weight : 0f;
                if (weight > 0f)
                {
                    total += weight;
                }
            }

            if (total <= 0f)
            {
                return null;
            }

            var roll = (float)random.NextDouble() * total;
            var seen = 0f;
            OfferingChoice last = null;
            for (var i = 0; i < legal.Count; i++)
            {
                var choice = legal[i];
                if (choice == null || choice.Weight <= 0f)
                {
                    continue;
                }

                last = choice;
                seen += choice.Weight;
                if (roll <= seen)
                {
                    return choice;
                }
            }

            return last;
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
