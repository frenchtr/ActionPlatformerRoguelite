using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions
{
    [CreateAssetMenu(
        fileName = "EvolveBoonProvider",
        menuName = "Action Platformer/Evolutions/Evolve Boon Provider")]
    public sealed class EvolveBoonProvider : ScriptableObject, IBoonProvider, IBoonWeightSource
    {
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private EvolutionDefinition[] evolutions = Array.Empty<EvolutionDefinition>();
        [SerializeField]
        private BoonWeightEntry[] weights = Array.Empty<BoonWeightEntry>();

        public string Description => this.description ?? string.Empty;

        public BoonKind Kind => BoonKind.Evolve;

        public float GetWeight(IBoon boon)
        {
            return BoonWeights.Get(this.weights, boon);
        }

        public IReadOnlyList<EvolutionDefinition> Evolutions => this.evolutions;

        public void CollectBoons(IRunHost host, ICollection<IBoon> into)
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

                if (!evolution.CanApply(host))
                {
                    continue;
                }

                into.Add(evolution);
            }
        }
    }
}
