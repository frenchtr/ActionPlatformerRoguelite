using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Relics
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
