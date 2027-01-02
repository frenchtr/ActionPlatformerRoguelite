using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// Application implementation of the Offerings draw interface. It collects and stamps
    /// candidates, runs the pure deal, applies the reported Pity changes, and records choices.
    /// </summary>
    public sealed class OfferingsDrawService : IOfferingsDraw
    {
        public OfferingDrawResult Draw(OfferingDrawRequest request)
        {
            if (request == null || request.Pool == null || request.Count <= 0)
            {
                return OfferingDrawResult.Empty;
            }

            if (request.Pool is not CompositeOfferingPool composite)
            {
                var drawn = request.Pool.Draw(
                    request.Count,
                    request.Host,
                    request.Random,
                    request.Exclude);
                return new OfferingDrawResult(drawn, Array.Empty<OfferingPityChange>());
            }

            IDraftSympathy sympathy = null;
            IOfferingPity pity = null;
            if (request.Host != null)
            {
                request.Host.TryGet(out sympathy);
                request.Host.TryGet(out pity);
            }
            var candidates = this.StampRanks(
                composite.CollectCandidates(request.Host, request.Exclude),
                request.Host);
            var result = OfferingDeal.Draw(
                candidates,
                request.Encounter,
                sympathy,
                pity,
                request.Count,
                request.Random);
            ApplyPity(pity, result);
            return result;
        }

        public void RecordChoice(OfferingDrawResult hand, OfferingChoice chosen, IRunHost host)
        {
            if (hand == null || host == null || !host.TryGet<IOfferingPity>(out var pity))
            {
                return;
            }

            var choices = hand.Choices;
            for (var i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                if (choice == null || !choice.IsBoon || choice.Boon.Rarity != BoonRarity.Epic)
                {
                    continue;
                }

                pity.NoteEpic(BoonIds.Of(choice.Boon), ReferenceEquals(choice, chosen));
            }
        }

        private static void ApplyPity(IOfferingPity pity, OfferingDrawResult result)
        {
            if (pity == null || result == null || result.PityChanges.Count == 0)
            {
                return;
            }

            var changes = result.PityChanges;
            for (var i = 0; i < changes.Count; i++)
            {
                var change = changes[i];
                if (change.Owed)
                {
                    pity.Owe(change.Encounter, change.Slot);
                }
                else
                {
                    pity.ClearOwed(change.Encounter, change.Slot);
                }
            }
        }

        private List<OfferingChoice> StampRanks(List<OfferingChoice> candidates, IRunHost host)
        {
            var stamped = new List<OfferingChoice>(candidates.Count);
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (choice == null || !choice.IsBoon)
                {
                    stamped.Add(choice);
                    continue;
                }

                stamped.Add(OfferingChoice.FromBoon(choice.Boon, NextRank(host, choice.Boon), choice.Weight));
            }

            return stamped;
        }

        private static int NextRank(IRunHost host, IBoon boon)
        {
            var count = boon is IBoonTemplate template
                ? BoonTemplateRules.CurrentRank(template, host)
                : BoonOfferRules.StackCount(host, boon);
            if (count < 1
                && boon is RelicDefinition relic
                && host != null
                && host.TryGet<IRelicInventory>(out var inventory)
                && inventory.Owns(relic))
            {
                count = 1;
            }

            return count + 1;
        }
    }
}
