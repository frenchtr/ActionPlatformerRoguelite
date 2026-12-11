using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics
{
    [CreateAssetMenu(
        fileName = "RelicBoonProvider",
        menuName = "Action Platformer/Relics/Relic Boon Provider")]
    public sealed class RelicBoonProvider : ScriptableObject, IBoonProvider
    {
        [SerializeField]
        private RelicDefinition[] relics = Array.Empty<RelicDefinition>();
        [SerializeField]
        private MetaProgressionService metaProgression;

        public BoonKind Kind => BoonKind.Relic;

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
