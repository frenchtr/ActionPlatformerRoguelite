using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    [CreateAssetMenu(
        fileName = "StaticBoonProvider",
        menuName = "Action Platformer/Boons/Static Boon Provider")]
    public sealed class StaticBoonProvider : ScriptableObject, IBoonProvider, IBoonWeightSource
    {
        [SerializeField]
        private BoonKind kind;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private ScriptableObject[] offerings = Array.Empty<ScriptableObject>();
        [SerializeField]
        private BoonWeightEntry[] weights = Array.Empty<BoonWeightEntry>();

        public string Description => this.description ?? string.Empty;

        public BoonKind Kind => this.kind == 0 ? BoonKind.StatUpgrade : this.kind;

        public float GetWeight(IBoon boon)
        {
            return BoonWeights.Get(this.weights, boon);
        }

        public void CollectBoons(IRunHost host, ICollection<IBoon> into)
        {
            if (into == null || this.offerings == null)
            {
                return;
            }

            for (var i = 0; i < this.offerings.Length; i++)
            {
                if (this.offerings[i] is not IBoon boon)
                {
                    continue;
                }

                if (!boon.CanApply(host))
                {
                    continue;
                }

                into.Add(boon);
            }
        }
    }
}
