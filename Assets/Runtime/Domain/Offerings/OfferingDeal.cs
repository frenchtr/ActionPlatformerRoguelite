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

            EnsureEliteRareOrBetter(candidates, used, result, encounter, take, random);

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
                if (!OfferingSlotRules.Allows(choice.Boon, next, slot, encounter, sympathy))
                {
                    continue;
                }

                if (slot == OfferingSlot.Featured && !choice.Boon.ChangesFightRule)
                {
                    continue;
                }

                legal.Add(choice);
            }

            if (legal.Count == 0)
            {
                var heal = UnusedHeal(candidates, used, random);
                if (encounter == OfferingEncounter.Elite
                    && WouldEraseLastRareOrBetter(used, heal, slot, candidates))
                {
                    var refill = UnusedRareOrBetter(candidates, used, random, preferFightRule: true);
                    if (refill != null)
                    {
                        return refill;
                    }
                }

                return heal;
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
                    return support[random.Next(support.Count)];
                }
            }

            return legal[random.Next(legal.Count)];
        }

        private static void EnsureEliteRareOrBetter(
            IReadOnlyList<OfferingChoice> candidates,
            List<OfferingChoice> used,
            List<OfferingChoice> result,
            OfferingEncounter encounter,
            int take,
            Random random)
        {
            if (encounter != OfferingEncounter.Elite || HasRareOrBetter(result))
            {
                return;
            }

            var refill = UnusedRareOrBetter(candidates, used, random, preferFightRule: true);
            if (refill == null)
            {
                return;
            }

            for (var i = 0; i < result.Count; i++)
            {
                if (result[i] != null && result[i].IsHeal)
                {
                    used.Remove(result[i]);
                    used.Add(refill);
                    result[i] = refill;
                    return;
                }
            }

            if (result.Count < take)
            {
                used.Add(refill);
                result.Add(refill);
            }
        }

        private static bool WouldEraseLastRareOrBetter(
            List<OfferingChoice> used,
            OfferingChoice heal,
            OfferingSlot slot,
            IReadOnlyList<OfferingChoice> candidates)
        {
            return heal != null
                && slot == OfferingSlot.Featured
                && !HasRareOrBetter(used)
                && HasUnusedRareOrBetter(candidates, used);
        }

        private static bool HasRareOrBetter(List<OfferingChoice> choices)
        {
            for (var i = 0; i < choices.Count; i++)
            {
                if (IsRareOrBetter(choices[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasUnusedRareOrBetter(
            IReadOnlyList<OfferingChoice> candidates,
            List<OfferingChoice> used)
        {
            return UnusedRareOrBetter(candidates, used, null, preferFightRule: false) != null;
        }

        private static OfferingChoice UnusedRareOrBetter(
            IReadOnlyList<OfferingChoice> candidates,
            List<OfferingChoice> used,
            Random random,
            bool preferFightRule)
        {
            var rare = new List<OfferingChoice>();
            var fightRule = new List<OfferingChoice>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (IsRareOrBetter(choice) && !Used(used, choice))
                {
                    rare.Add(choice);
                    if (choice.Boon.ChangesFightRule)
                    {
                        fightRule.Add(choice);
                    }
                }
            }

            var pool = preferFightRule && fightRule.Count > 0 ? fightRule : rare;
            if (pool.Count == 0)
            {
                return null;
            }

            if (random == null)
            {
                return pool[0];
            }

            return pool[random.Next(pool.Count)];
        }

        private static bool IsRareOrBetter(OfferingChoice choice)
        {
            return choice != null
                && choice.IsBoon
                && choice.Boon.Rarity >= BoonRarity.Rare;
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
