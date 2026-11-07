using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "OfferingPool",
        menuName = "Action Platformer/Offerings/Offering Pool")]
    public sealed class OfferingPool : ScriptableObject
    {
        [SerializeField]
        private OfferingDefinition[] offerings = Array.Empty<OfferingDefinition>();

        public IReadOnlyList<OfferingDefinition> Offerings => this.offerings;

        /// <summary>
        /// Draws up to <paramref name="count"/> distinct offerings from the pool.
        /// </summary>
        public IReadOnlyList<IOffering> Draw(int count, System.Random random = null)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (this.offerings == null || this.offerings.Length == 0 || count == 0)
            {
                return Array.Empty<IOffering>();
            }

            var candidates = new List<OfferingDefinition>(this.offerings.Length);
            for (var i = 0; i < this.offerings.Length; i++)
            {
                if (this.offerings[i] != null)
                {
                    candidates.Add(this.offerings[i]);
                }
            }

            if (candidates.Count == 0)
            {
                return Array.Empty<IOffering>();
            }

            random ??= new System.Random();
            var take = Math.Min(count, candidates.Count);

            // Partial Fisher–Yates: shuffle only the prefix we need.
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
    }
}
