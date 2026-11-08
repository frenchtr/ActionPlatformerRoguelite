using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "OfferingPool",
        menuName = "Action Platformer/Offerings/Offering Pool")]
    public sealed class OfferingPool : ScriptableObject, IOfferingProvider
    {
        [SerializeField]
        private OfferingDefinition[] offerings = Array.Empty<OfferingDefinition>();

        public IReadOnlyList<OfferingDefinition> Offerings => this.offerings;

        public OfferingKind Kind => OfferingKind.Sustain;

        public void CollectCandidates(IOfferingHost host, ICollection<IOffering> into)
        {
            if (into == null || this.offerings == null)
            {
                return;
            }

            for (var i = 0; i < this.offerings.Length; i++)
            {
                var offering = this.offerings[i];
                if (offering == null)
                {
                    continue;
                }

                if (!offering.CanOffer(host))
                {
                    continue;
                }

                into.Add(offering);
            }
        }
    }
}
