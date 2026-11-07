using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "StaticOfferingProvider",
        menuName = "Action Platformer/Offerings/Static Offering Provider")]
    public sealed class StaticOfferingProvider : ScriptableObject, IOfferingProvider
    {
        [SerializeField]
        private OfferingKind kind;
        [SerializeField]
        private ScriptableObject[] offerings = Array.Empty<ScriptableObject>();

        public OfferingKind Kind => this.kind;

        public void CollectCandidates(IOfferingHost host, ICollection<IOffering> into)
        {
            if (into == null || this.offerings == null)
            {
                return;
            }

            for (var i = 0; i < this.offerings.Length; i++)
            {
                if (this.offerings[i] is not IOffering offering)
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
