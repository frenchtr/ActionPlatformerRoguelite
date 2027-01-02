using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics
{
    [CreateAssetMenu(
        fileName = "RelicBoonProvider",
        menuName = "Action Platformer/Relics/Relic Boon Provider")]
    public sealed class RelicBoonProvider : ScriptableObject, IBoonProvider, IBoonWeightSource
    {
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private RelicDefinition[] relics = Array.Empty<RelicDefinition>();
        [SerializeField]
        private BoonWeightEntry[] weights = Array.Empty<BoonWeightEntry>();
        [SerializeField]
        private MetaProgressionService metaProgression;

        public string Description => this.description ?? string.Empty;

        public BoonKind Kind => BoonKind.Relic;

        public float GetWeight(IBoon boon)
        {
            return BoonWeights.Get(this.weights, boon);
        }

        public IReadOnlyList<RelicDefinition> Relics => this.relics;

        public void CollectBoons(IRunHost host, ICollection<IBoon> into)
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

                if (!relic.CanApply(host))
                {
                    continue;
                }

                into.Add(relic);
            }
        }
    }
}
