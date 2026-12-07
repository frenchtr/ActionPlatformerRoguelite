using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "CompositeOfferingPool",
        menuName = "Action Platformer/Offerings/Composite Offering Pool")]
    public sealed class CompositeOfferingPool : ScriptableObject, IOfferingPool
    {
        [SerializeField]
        private ScriptableObject[] providers = Array.Empty<ScriptableObject>();

        public IReadOnlyList<IOffering> Draw(
            int count,
            IOfferingHost host,
            System.Random random = null,
            IReadOnlyCollection<IOffering> exclude = null)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (count == 0 || this.providers == null || this.providers.Length == 0)
            {
                return Array.Empty<IOffering>();
            }

            var candidates = this.CollectCandidates(host, exclude);
            if (candidates.Count == 0)
            {
                return Array.Empty<IOffering>();
            }

            random ??= new System.Random();
            var take = Math.Min(count, candidates.Count);

            for (var i = 0; i < take; i++)
            {
                var swapIndex = random.Next(i, candidates.Count);
                (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
            }

            var result = new IOffering[take];
            for (var i = 0; i < take; i++)
            {
                result[i] = candidates[i];
            }

            return result;
        }

        /// <summary>
        /// Draws one offerable candidate of <paramref name="kind"/> from the same providers a room reward uses.
        /// </summary>
        public IOffering DrawOfKind(OfferingKind kind, IOfferingHost host, System.Random random = null)
        {
            var candidates = this.CollectCandidates(host, null);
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

        public List<IOffering> CollectCandidates(IOfferingHost host, IReadOnlyCollection<IOffering> exclude = null)
        {
            var candidates = new List<IOffering>();
            if (this.providers == null)
            {
                return candidates;
            }

            for (var i = 0; i < this.providers.Length; i++)
            {
                if (this.providers[i] is not IOfferingProvider provider)
                {
                    continue;
                }

                provider.CollectCandidates(host, candidates);
            }

            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                var offering = candidates[i];
                if (offering == null || !offering.CanOffer(host) || IsExcluded(offering, exclude))
                {
                    candidates.RemoveAt(i);
                }
            }

            return candidates;
        }

        private static bool IsExcluded(IOffering offering, IReadOnlyCollection<IOffering> exclude)
        {
            if (exclude == null)
            {
                return false;
            }

            foreach (var item in exclude)
            {
                if (ReferenceEquals(item, offering))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
