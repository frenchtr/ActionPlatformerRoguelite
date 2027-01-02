using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Offerings
{
    [CreateAssetMenu(
        fileName = "CompositeOfferingPool",
        menuName = "Action Platformer/Offerings/Composite Offering Pool")]
    public sealed class CompositeOfferingPool : ScriptableObject, IOfferingPool
    {
        [SerializeField]
        private ScriptableObject[] providers = Array.Empty<ScriptableObject>();

        public IReadOnlyList<OfferingChoice> Draw(
            int count,
            IRunHost host,
            System.Random random = null,
            IReadOnlyCollection<OfferingChoice> exclude = null)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (count == 0 || this.providers == null || this.providers.Length == 0)
            {
                return Array.Empty<OfferingChoice>();
            }

            var candidates = this.CollectCandidates(host, exclude);
            if (candidates.Count == 0)
            {
                return Array.Empty<OfferingChoice>();
            }

            random ??= new System.Random();
            var remaining = new List<OfferingChoice>(candidates);
            var take = Math.Min(count, remaining.Count);
            var result = new List<OfferingChoice>(take);
            for (var i = 0; i < take; i++)
            {
                var pick = OfferingDeal.PickWeighted(remaining, random);
                if (pick == null)
                {
                    break;
                }

                result.Add(pick);
                remaining.Remove(pick);
            }

            return result;
        }

        public IBoon DrawBoon(BoonKind kind, IRunHost host, System.Random random = null)
        {
            var collected = this.CollectWeightedBoons(host, null);
            var weighted = new List<OfferingChoice>();
            for (var i = 0; i < collected.Count; i++)
            {
                if (collected[i].Boon != null && collected[i].Boon.Kind == kind)
                {
                    weighted.Add(OfferingChoice.FromBoon(collected[i].Boon, 1, collected[i].Weight));
                }
            }

            if (weighted.Count == 0)
            {
                return null;
            }

            random ??= new System.Random();
            var pick = OfferingDeal.PickWeighted(weighted, random);
            return pick != null ? pick.Boon : weighted[random.Next(weighted.Count)].Boon;
        }

        public List<IBoon> CollectEligibleBoons(IRunHost host)
        {
            return this.CollectBoons(host, null);
        }

        public HealOffering DrawHeal(IRunHost host, System.Random random = null)
        {
            var candidates = this.CollectHeals(host, null);
            if (candidates.Count == 0)
            {
                return null;
            }

            random ??= new System.Random();
            return candidates[random.Next(candidates.Count)];
        }

        public List<OfferingChoice> CollectCandidates(IRunHost host, IReadOnlyCollection<OfferingChoice> exclude = null)
        {
            var choices = new List<OfferingChoice>();
            var seen = new HashSet<IBoon>();
            var boons = this.CollectWeightedBoons(host, exclude);
            for (var i = 0; i < boons.Count; i++)
            {
                if (boons[i].Boon == null || !seen.Add(boons[i].Boon))
                {
                    continue;
                }

                choices.Add(OfferingChoice.FromBoon(boons[i].Boon, 0, boons[i].Weight));
            }

            var heals = this.CollectHeals(host, exclude);
            for (var i = 0; i < heals.Count; i++)
            {
                choices.Add(OfferingChoice.FromHeal(heals[i]));
            }

            return choices;
        }

        private List<IBoon> CollectBoons(IRunHost host, IReadOnlyCollection<OfferingChoice> exclude)
        {
            var weighted = this.CollectWeightedBoons(host, exclude);
            var candidates = new List<IBoon>(weighted.Count);
            for (var i = 0; i < weighted.Count; i++)
            {
                candidates.Add(weighted[i].Boon);
            }

            return candidates;
        }

        private List<WeightedBoon> CollectWeightedBoons(IRunHost host, IReadOnlyCollection<OfferingChoice> exclude)
        {
            var candidates = new List<WeightedBoon>();
            if (this.providers == null)
            {
                return candidates;
            }

            var seen = new HashSet<IBoon>();
            for (var i = 0; i < this.providers.Length; i++)
            {
                if (this.providers[i] is not IBoonProvider provider)
                {
                    continue;
                }

                var collected = new List<IBoon>();
                provider.CollectBoons(host, collected);
                var weights = provider as IBoonWeightSource;
                for (var b = 0; b < collected.Count; b++)
                {
                    var boon = collected[b];
                    if (boon == null
                        || !boon.CanApply(host)
                        || IsExcluded(boon as UnityEngine.Object, exclude)
                        || !seen.Add(boon))
                    {
                        continue;
                    }

                    var weight = weights != null ? weights.GetWeight(boon) : 1f;
                    candidates.Add(new WeightedBoon(boon, weight));
                }
            }

            return candidates;
        }

        private readonly struct WeightedBoon
        {
            public WeightedBoon(IBoon boon, float weight)
            {
                this.Boon = boon;
                this.Weight = weight;
            }

            public IBoon Boon { get; }

            public float Weight { get; }
        }

        private List<HealOffering> CollectHeals(IRunHost host, IReadOnlyCollection<OfferingChoice> exclude)
        {
            var candidates = new List<HealOffering>();
            if (this.providers == null)
            {
                return candidates;
            }

            for (var i = 0; i < this.providers.Length; i++)
            {
                if (this.providers[i] is IHealOfferingProvider provider)
                {
                    provider.CollectHeals(host, candidates);
                }
            }

            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                var heal = candidates[i];
                if (heal == null || !heal.CanOffer(host) || IsExcluded(heal, exclude))
                {
                    candidates.RemoveAt(i);
                }
            }

            return candidates;
        }

        private static bool IsExcluded(UnityEngine.Object asset, IReadOnlyCollection<OfferingChoice> exclude)
        {
            if (exclude == null || asset == null)
            {
                return false;
            }

            foreach (var item in exclude)
            {
                if (item != null && ReferenceEquals(item.Asset, asset))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
