using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions
{
    [CreateAssetMenu(
        fileName = "EvolveOfferingProvider",
        menuName = "Action Platformer/Evolutions/Evolve Offering Provider")]
    public sealed class EvolveOfferingProvider : ScriptableObject, IOfferingProvider
    {
        [SerializeField]
        private EvolutionDefinition[] evolutions = Array.Empty<EvolutionDefinition>();

        public OfferingKind Kind => OfferingKind.Evolve;

        public IReadOnlyList<EvolutionDefinition> Evolutions => this.evolutions;

        public void CollectCandidates(IOfferingHost host, ICollection<IOffering> into)
        {
            if (into == null || this.evolutions == null)
            {
                return;
            }

            for (var i = 0; i < this.evolutions.Length; i++)
            {
                var evolution = this.evolutions[i];
                if (evolution == null)
                {
                    continue;
                }

                if (!evolution.CanOffer(host))
                {
                    continue;
                }

                into.Add(evolution);
            }
        }
    }
}
