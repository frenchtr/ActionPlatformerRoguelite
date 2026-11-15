using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
{
    [CreateAssetMenu(
        fileName = "RelicOfferingProvider",
        menuName = "Action Platformer/Relics/Relic Offering Provider")]
    public sealed class RelicOfferingProvider : ScriptableObject, IOfferingProvider
    {
        [SerializeField]
        private RelicDefinition[] relics = Array.Empty<RelicDefinition>();
        [SerializeField]
        private MetaProgressionService metaProgression;

        public OfferingKind Kind => OfferingKind.Relic;

        public IReadOnlyList<RelicDefinition> Relics => this.relics;

        public void CollectCandidates(IOfferingHost host, ICollection<IOffering> into)
        {
            if (into == null || this.relics == null)
            {
                return;
            }

            for (var i = 0; i < this.relics.Length; i++)
            {
                var relic = this.relics[i];
                if (relic == null)
                {
                    continue;
                }

                if (relic.RequiresMetaUnlock
                    && (this.metaProgression == null || !this.metaProgression.IsRelicUnlocked(relic)))
                {
                    continue;
                }

                if (!relic.CanOffer(host))
                {
                    continue;
                }

                into.Add(relic);
            }
        }
    }
}
