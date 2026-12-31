using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Offerings
{
    [CreateAssetMenu(
        fileName = "OfferingPool",
        menuName = "Action Platformer/Offerings/Offering Pool")]
    public sealed class OfferingPool : ScriptableObject, IBoonProvider, IHealOfferingProvider
    {
        [SerializeField]
        private ScriptableObject[] offerings = Array.Empty<ScriptableObject>();

        public IReadOnlyList<ScriptableObject> Offerings => this.offerings;

        public BoonKind Kind => BoonKind.StatUpgrade;

        public void CollectBoons(IRunHost host, ICollection<IBoon> into)
        {
            if (into == null || this.offerings == null)
            {
                return;
            }

            for (var i = 0; i < this.offerings.Length; i++)
            {
                if (this.offerings[i] is not IBoon boon || !boon.CanApply(host))
                {
                    continue;
                }

                into.Add(boon);
            }
        }

        public void CollectHeals(IRunHost host, ICollection<HealOffering> into)
        {
            if (into == null || this.offerings == null)
            {
                return;
            }

            for (var i = 0; i < this.offerings.Length; i++)
            {
                if (this.offerings[i] is not HealOffering heal || !heal.CanOffer(host))
                {
                    continue;
                }

                into.Add(heal);
            }
        }
    }
}
