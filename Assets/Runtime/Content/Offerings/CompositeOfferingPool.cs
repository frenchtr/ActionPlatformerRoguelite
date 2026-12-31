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
            var take = Math.Min(count, candidates.Count);

            for (var i = 0; i < take; i++)
            {
                var swapIndex = random.Next(i, candidates.Count);
                (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
            }

            var result = new OfferingChoice[take];
            for (var i = 0; i < take; i++)
            {
                result[i] = candidates[i];
            }

            return result;
        }

        public IBoon DrawBoon(BoonKind kind, IRunHost host, System.Random random = null)
        {
            var candidates = this.CollectBoons(host, null);
            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                if (candidates[i] == null || candidates[i].Kind != kind)
                {
                    candidates.RemoveAt(i);
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            random ??= new System.Random();
            return candidates[random.Next(candidates.Count)];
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
            var boons = this.CollectBoons(host, exclude);
            for (var i = 0; i < boons.Count; i++)
            {
                choices.Add(OfferingChoice.FromBoon(boons[i]));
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
            var candidates = new List<IBoon>();
            if (this.providers == null)
            {
                return candidates;
            }

            for (var i = 0; i < this.providers.Length; i++)
            {
                if (this.providers[i] is IBoonProvider provider)
                {
                    provider.CollectBoons(host, candidates);
                }
            }

            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                var boon = candidates[i];
                if (boon == null || !boon.CanApply(host) || IsExcluded(boon as UnityEngine.Object, exclude))
                {
                    candidates.RemoveAt(i);
                }
            }

            return candidates;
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
